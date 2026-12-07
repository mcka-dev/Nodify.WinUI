using System.Collections.ObjectModel;
using System.Numerics;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Nodify;
using Nodify.Interactivity;
using Windows.Foundation;
using Windows.Win32.UI.Input.KeyboardAndMouse;
using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace ContractClient;

public sealed partial class ContractView
{
    private async Task VerifyCuttingAsync(Window window, bool nativeInput)
    {
        var editorModel = new object();
        var firstModel = new object();
        var secondModel = new object();
        var customModel = new object();
        var derivedModel = new object();
        var first = Horizontal(new Connection(), 35, firstModel);
        var second = Horizontal(new LineConnection(), 65, secondModel);
        var derived = Horizontal(new ProbeConnection(), 90, derivedModel);
        var custom = new ConnectionContainer
        {
            Content = customModel,
            ContentTemplate = (DataTemplate)XamlReader.Load("""
                <DataTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                              xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
                    <Grid Width="145"
                          Height="115">
                        <Path x:Name="CutBezier"
                              Stretch="None"
                              Data="M 10,10 C 10,80 130,80 130,10"
                              Stroke="Red"
                              StrokeThickness="2" />
                        <Path x:Name="CutTwin"
                              Stretch="None"
                              Data="M 10,12 C 10,82 130,82 130,12"
                              Stroke="Blue"
                              StrokeThickness="2" />
                    </Grid>
                </DataTemplate>
                """)
        };
        var connections = new ObservableCollection<object>
        {
            new ConnectionContainer { Content = first },
            new ConnectionContainer { Content = second },
            new ConnectionContainer { Content = derived },
            custom
        };
        var editor = new NodifyEditor
        {
            Width = 260,
            Height = 145,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            DataContext = editorModel,
            Connections = connections,
            InputGestures = new EditorGestures(),
            DisableAutoPanning = true
        };
        var removed = new List<object?>();
        var trace = new List<string>();
        editor.RemoveConnectionCommand = new RelayCommand<object>(removed.Add);
        editor.CuttingStartedCommand = new RelayCommand<object>(value =>
        {
            Require(ReferenceEquals(value, editorModel) && editor.IsCutting, "Invalid cutting start parameter or state.");
            trace.Add("start");
        });
        editor.CuttingCompletedCommand = new RelayCommand<object>(value =>
        {
            Require(ReferenceEquals(value, editorModel) && !editor.IsCutting, "Invalid cutting completion parameter or state.");
            trace.Add("complete");
        });

        bool preview = NodifyEditor.EnableCuttingLinePreview;
        bool cancel = NodifyEditor.AllowCuttingCancellation;
        bool registerPath = NodifyEditor.CuttingConnectionTypes.Add(typeof(Path));
        bool toggle = EditorState.EnableToggledCuttingMode;
        NodifyEditor.EnableCuttingLinePreview = true;
        NodifyEditor.AllowCuttingCancellation = true;
        EditorState.EnableToggledCuttingMode = false;
        Host.Children.Add(editor);
        try
        {
            await WaitForAsync(() => first.IsLoaded && second.IsLoaded && custom.IsLoaded && custom.Connection is Grid,
                "Loaded cutting connection visuals");
            editor.UpdateLayout();
            var path = FindVisual<Path>(custom, element => element.Name == "CutBezier");
            var twin = FindVisual<Path>(custom, element => element.Name == "CutTwin");
            var overlay = FindVisual<CuttingLine>(editor, element => element.Name == "PART_CuttingLine");
            Require(!overlay.IsHitTestVisible && overlay.Visibility == Visibility.Collapsed, "The idle cutting overlay blocks input.");

            var start = new Point(70, 18);
            var end = new Point(70, 109);
            editor.BeginCutting(start);
            editor.BeginCutting(new Point(150, 140));
            editor.UpdateCuttingLine(new Point(70, 25));
            Require(!CuttingLine.GetIsOverElement(path), "A bounds-only hit reported a false intersection with a cubic.");
            editor.UpdateCuttingLine(new Vector2(0, 84));
            Require(editor.CuttingLineStart == start && editor.CuttingLineEnd == end, "Cut points changed coordinate space.");
            if (!CuttingLine.GetIsOverElement(first) || !CuttingLine.GetIsOverElement(second) ||
                !CuttingLine.GetIsOverElement(path) || !CuttingLine.GetIsOverElement(twin) ||
                CuttingLine.GetIsOverElement(derived))
            {
                var graph = (UIElement?)editor.ItemsPanelRoot ?? editor;
                string diagnostics = string.Join(System.Environment.NewLine,
                    new FrameworkElement[] { first, second, path, twin, derived }.Select(DescribeCutVisual));
                throw new InvalidOperationException($"Cut preview did not use rendered geometry and exact runtime registration.{System.Environment.NewLine}{diagnostics}");

                string DescribeCutVisual(FrameworkElement element)
                {
                    var transform = graph.TransformToVisual(element);
                    Point localStart = transform.TransformPoint(start);
                    Point localEnd = transform.TransformPoint(end);
                    var geometry = element is BaseConnection connection ? connection.ConnectionGeometry : (element as Path)?.Data;
                    string hit = element is BaseConnection builtIn
                        ? builtIn.IntersectsCut(localStart, localEnd).ToString() : "n/a";
                    var actual = element is Path customPath ? customPath.GeometryTransform?.TransformPoint(default) : null;
                    return $"{element.GetType().Name}/{element.Name}: over={CuttingLine.GetIsOverElement(element)}, loaded={element.IsLoaded}, hitVisible={element.IsHitTestVisible}, layout={element.RenderSize}, directHit={hit}, geometry={geometry?.GetType().Name} ({geometry?.Bounds}), figures={(geometry as PathGeometry)?.Figures.Count}, stretch origin={actual}, local stroke={localStart}->{localEnd}";
                }
            }
            editor.ViewportZoom = 2;
            editor.ViewportLocation = new Point(8, 4);
            double onePixel = 1 / editor.XamlRoot.RasterizationScale;
            Require(overlay.Visibility == Visibility.Visible && Near(overlay.StartPoint, new Point(124, 28)) &&
                Near(overlay.EndPoint, new Point(124, 210)) && overlay.StrokeThickness == 3,
                $"The cutting overlay did not use viewport coordinates with a screen-sized stroke. Start={overlay.StartPoint}, end={overlay.EndPoint}, width={overlay.StrokeThickness}.");
            editor.CancelCutting();
            Require(removed.Count == 0 && !CuttingLine.GetIsOverElement(first) && !CuttingLine.GetIsOverElement(path),
                "Canceling a cut retained preview or removed a connection.");
            Require(trace.SequenceEqual(new[] { "start", "complete" }), "Cutting start/completion command order changed.");
            editor.ViewportZoom = 1;
            editor.ViewportLocation = default;

            NodifyEditor.AllowCuttingCancellation = false;
            editor.BeginCutting(start);
            editor.UpdateCuttingLine(end);
            editor.CancelCutting();
            editor.EndCutting();
            Require(removed.SequenceEqual(new[] { customModel, secondModel, firstModel }) &&
                overlay.Visibility == Visibility.Collapsed && !CuttingLine.GetIsOverElement(twin),
                "Cutting removed the wrong models, ignored visual order, or removed the custom model twice.");

            editor.RemoveConnectionCommand = new RelayCommand<object>(removed.Add, value => !ReferenceEquals(value, secondModel));
            removed.Clear();
            editor.BeginCutting(start);
            editor.UpdateCuttingLine(end);
            editor.EndCutting();
            Require(removed.SequenceEqual(new[] { customModel, firstModel }), "The editor remove command ignored CanExecute.");

            editor.RemoveConnectionCommand = null;
            var localParameters = new List<object?>();
            first.DisconnectCommand = new RelayCommand<object>(localParameters.Add);
            editor.BeginCutting(new Point(70, 28));
            editor.UpdateCuttingLine(new Point(70, 45));
            editor.EndCutting();
            Require(localParameters.Count == 1 && localParameters[0] == null,
                "Cutting did not fall back to BaseConnection.Remove and its local null command argument.");
            Console.WriteLine("PASS WPF cutting path intersection and exact types, template visuals, preview, removal order/deduplication and cancellation");

            if (!nativeInput)
                return;
            NodifyEditor.AllowCuttingCancellation = true;
            editor.RemoveConnectionCommand = new RelayCommand<object>(removed.Add);
            removed.Clear();
            var fromScreen = NativePointer.ToScreen(window, editor, start);
            var toScreen = NativePointer.ToScreen(window, editor, end);
            await NativePointer.CutAsync(window, fromScreen, toScreen, () => editor.IsCutting,
                () => CuttingLine.GetIsOverElement(second), async () =>
                    await NativePointer.PressKeyAsync(window, toScreen, VIRTUAL_KEY.VK_ESCAPE, null,
                        () => !editor.IsCutting, "Escape cancels the captured cut"));
            Require(removed.Count == 0 && !CuttingLine.GetIsOverElement(second), "Native Escape committed a cut.");

            await NativePointer.CutAsync(window, fromScreen, toScreen, () => editor.IsCutting,
                () => CuttingLine.GetIsOverElement(second));
            Require(removed.SequenceEqual(new[] { customModel, secondModel, firstModel }),
                "Releasing the native cut missed intersections or changed removal order.");
            Require(editor.PointerCaptures == null || editor.PointerCaptures.Count == 0, "Cut left a native capture.");
            Console.WriteLine("PASS native Alt+Shift cut, modifier release before button-up and Escape cancellation");

            bool Near(Point actual, Point expected) =>
                Math.Abs(actual.X - expected.X) <= onePixel && Math.Abs(actual.Y - expected.Y) <= onePixel;
        }
        finally
        {
            Host.Children.Remove(editor);
            NodifyEditor.EnableCuttingLinePreview = preview;
            NodifyEditor.AllowCuttingCancellation = cancel;
            EditorState.EnableToggledCuttingMode = toggle;
            if (registerPath)
                NodifyEditor.CuttingConnectionTypes.Remove(typeof(Path));
        }

        static T Horizontal<T>(T connection, double y, object model) where T : BaseConnection
        {
            connection.Source = new Point(10, y);
            connection.Target = new Point(130, y);
            connection.SourceOffset = connection.TargetOffset = default;
            connection.DataContext = model;
            connection.Stroke = new SolidColorBrush(Colors.Black);
            connection.StrokeThickness = 2;
            return connection;
        }
    }
}

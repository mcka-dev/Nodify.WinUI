using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Nodify;
using Nodify.Events;
using Windows.Foundation;
using Windows.Win32.UI.Input.KeyboardAndMouse;
using ItemContainer = Nodify.ItemContainer;
using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace ContractClient;

public sealed partial class ContractView
{
    private async Task VerifyConnectionLayerAsync(Window window, bool nativeInput)
    {
        var editor = new NodifyEditor
        {
            Width = 260,
            Height = 158,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            DisableAutoPanning = true,
            ViewportLocation = new Point(-20, -12),
            ViewportZoom = 1.25,
        };
        var items = new ObservableCollection<object>();
        var selected = new ObservableCollection<object>();
        var lower = MakeLine("Lower");
        var upper = MakeLine("Upper");
        var first = new ConnectionContainer { IsSelectable = true, Content = lower };
        var second = new ConnectionContainer { IsSelectable = true, Content = upper };
        var node = new ItemContainer { Width = 24, Height = 20, Location = new Point(15, 85) };
        editor.Items.Add(node);
        items.Add(first);
        items.Add(second);
        editor.Connections = items;
        editor.SelectedConnections = selected;
        // The shared fixture also places its persistent editor in this host.
        bool wasHitTestVisible = Editor.IsHitTestVisible;
        Editor.IsHitTestVisible = false;
        Canvas.SetZIndex(editor, 1);
        ConnectionEventHandler? disconnectObserver = null;
        Host.Children.Add(editor);
        try
        {
            await WaitForAsync(() => lower.IsLoaded && upper.IsLoaded && editor.ConnectionsHost?.ContainerFromItem(second) == second,
                "Separate connections layer layout");
            var path = FindVisual<Path>(upper, element => element.Name == "PART_Path");
            var outline = FindVisual<Path>(upper, element => element.Name == "PART_Outline");
            var label = FindVisual<Border>(upper, element => element.Name == "PART_Label");
            var text = FindVisual<TextBlock>(upper, element => element.Name == "PART_LabelText");
            bool hit = upper.ContainsPoint(new Point(80, 40));
            bool miss = !upper.ContainsPoint(new Point(80, 67));
            Require(hit && miss, $"The connection hit test did not use the painted path. Hit={hit}, miss={miss}, " +
                $"bounds={path.Data.Bounds}, origin={upper.TransformToVisual(path).TransformPoint(default)}, " +
                $"geometry transform={path.GeometryTransform?.TransformPoint(default)}, stroke={upper.StrokeThickness}.");
            Require(path.Data == upper.ConnectionGeometry && outline.Data?.Bounds == path.Data.Bounds &&
                path.StrokeDashArray.Count == 2 && path.StrokeDashOffset == 1 && path.StrokeEndLineCap == PenLineCap.Round,
                "Stroke properties or shared outline geometry did not reach the native Path.");
            await WaitForAsync(() => label.ActualWidth > 0 && label.Visibility == Visibility.Visible, "Connection label layout");
            Require(text.Text == "Upper" && text.FontSize == 14 && text.Foreground == upper.Foreground &&
                Math.Abs(Canvas.GetLeft(label) + label.ActualWidth / 2 - 88) < 1 &&
                Math.Abs(Canvas.GetTop(label) + label.ActualHeight / 2 - 40) < 1,
                "Connection label was not measured at the middle of the graph path.");
            Require(editor.ItemsExtent == new Rect(15, 85, 24, 20), "Connection changed the node extent.");

            selected.Add(first);
            Require(first.IsSelected && BaseConnection.GetIsSelected(lower) && !second.IsSelected &&
                ReferenceEquals(editor.SelectedConnection, first), "SelectedConnections did not update the visual and SelectedConnection.");
            second.Select(SelectionType.Replace);
            Require(!first.IsSelected && second.IsSelected && selected.SequenceEqual(new object[] { second }),
                "Connection replacement did not update the selection source.");
            editor.SelectedConnection = first;
            Require(first.IsSelected && !second.IsSelected && selected.SequenceEqual(new object[] { first }),
                "The SelectedConnection setter did not update the selected list and visual.");
            editor.CanSelectMultipleConnections = false;
            second.Select(SelectionType.Append);
            Require(!first.IsSelected && second.IsSelected && selected.SequenceEqual(new object[] { second }),
                "Single selection accepted a second connection.");
            editor.CanSelectMultipleConnections = true;
            editor.Select(node);
            Require(selected.Count == 0 && !second.IsSelected && node.IsSelected, "Replacing node selection did not clear connections.");
            Console.WriteLine("PASS connection host, path styling, hit test, measured label and independent selection");

            var trace = new List<string>();
            bool suppress = false;
            bool allowLocal = true;
            Point split = new(75, 40);
            BaseConnection.AddSplitHandler(editor, (sender, args) =>
            {
                Require(ReferenceEquals(sender, editor) && ReferenceEquals(args.Source, upper) && Equals(args.Connection, "Upper"),
                    "Split did not route the original connection and model.");
                split = args.SplitLocation;
                args.Handled = suppress;
                trace.Add("split-event");
            });
            upper.SplitCommand = new RelayCommand<object>(parameter =>
            {
                Require(parameter is Point value && value == split, "Split command has incorrect graph coordinates.");
                trace.Add("split-command");
            }, _ => allowLocal);
            editor.RemoveConnectionCommand = new RelayCommand<object>(parameter =>
            {
                Require(Equals(parameter, "Upper"), "Editor remove command has an incorrect model.");
                trace.Add("remove-editor");
            });
            upper.DisconnectCommand = new RelayCommand<object>(parameter =>
            {
                Require(parameter == null, "Local disconnect command must receive null.");
                trace.Add("remove-local");
            });
            disconnectObserver = (_, args) =>
            {
                Require(args.Source == upper, "The wrong connection was disconnected.");
                trace.Add("remove-observer");
            };
            BaseConnection.AddDisconnectHandler(Host, disconnectObserver, handledEventsToo: true);

            upper.SplitAtLocation(split);
            upper.Remove();
            Require(trace.SequenceEqual(new[] { "split-event", "split-command", "remove-editor", "remove-observer", "remove-local" }),
                "Split and disconnect events or commands executed out of order.");
            trace.Clear();
            suppress = true;
            upper.SplitAtLocation(split);
            suppress = false;
            allowLocal = false;
            upper.SplitAtLocation(split);
            Require(trace.SequenceEqual(new[] { "split-event", "split-event" }), "Handled or disabled split still executed its command.");
            allowLocal = true;
            Console.WriteLine("PASS connection split and disconnect route, arguments, handling and CanExecute");

            if (nativeInput)
            {
                trace.Clear();
                var location = NativePointer.ToScreen(window, upper, new Point(80, 40));
                var inputTrace = new List<string>();
                foreach (var (element, description) in new (UIElement, string)[]
                    { (editor, "editor"), (first, "lower"), (second, "upper"), (path, "path") })
                {
                    element.AddHandler(PointerPressedEvent, new PointerEventHandler((_, args) =>
                        inputTrace.Add($"{description}:down:{args.OriginalSource.GetType().Name}:{args.Handled}")), true);
                    element.AddHandler(PointerReleasedEvent, new PointerEventHandler((_, args) =>
                        inputTrace.Add($"{description}:up:{args.OriginalSource.GetType().Name}:{args.Handled}")), true);
                    element.AddHandler(PointerCaptureLostEvent, new PointerEventHandler((_, _) =>
                        inputTrace.Add($"{description}:lost")), true);
                }
                Require(editor.Focus(FocusState.Programmatic), "The connection test editor could not acquire initial focus.");
                try
                {
                    await NativePointer.ClickAsync(window, location, false, false, () => second.IsSelected);
                }
                catch (TimeoutException exception)
                {
                    var hostPoint = upper.TransformToVisual(window.Content).TransformPoint(new Point(80, 40));
                    var hits = VisualTreeHelper.FindElementsInHostCoordinates(hostPoint, window.Content)
                        .Select(visual => $"{visual.GetType().Name}/{(visual as FrameworkElement)?.Name}");
                    throw new InvalidOperationException($"Connection click at {hostPoint} hit {string.Join(", ", hits)}. " +
                        $"Render sizes container {second.RenderSize}, control {upper.RenderSize}, path {path.RenderSize}, outline {outline.RenderSize}. " +
                        $"Selected upper={second.IsSelected}, lower={first.IsSelected}, focusing={second.FocusState}; " +
                        $"{string.Join(", ", inputTrace)}.", exception);
                }
                var focus = FindVisual<Path>(upper, element => element.Name == "PART_FocusOutline");
                Require(!first.IsSelected && !node.IsSelected && ReferenceEquals(FocusManager.GetFocusedElement(editor.XamlRoot), second) &&
                    focus.Visibility == Visibility.Visible && focus.Data?.Bounds == path.Data.Bounds,
                    "Native hit did not prioritize the upper overlapping connection or show its focus outline.");
                await NativePointer.ClickConnectionAsync(window, location, () => trace.Contains("split-command"), doubleClick: true);
                Require(Math.Abs(split.X - 80) <= 1 && Math.Abs(split.Y - 40) <= 1, $"Native split used {split} instead of graph coordinates.");
                await NativePointer.ClickConnectionAsync(window, location, () => trace.Contains("remove-local"), modifier: VIRTUAL_KEY.VK_MENU);
                Require(trace.Contains("remove-editor"), "Native disconnect did not reach the editor command.");
                Console.WriteLine("PASS native topmost connection selection, focus geometry, split and disconnect");
            }

            items.Remove(second);
            await WaitForAsync(() => editor.ConnectionsHost?.ContainerFromItem(second) == null, "Removed connection container");
            Require(!selected.Contains(second), "The selected source retained a removed connection.");

            var template = (DataTemplate)XamlReader.Load("""
                <DataTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                              xmlns:local="using:Nodify">
                    <local:LineConnection Source="0,10" Target="180,10" Text="{Binding}" />
                </DataTemplate>
                """);
            editor.ConnectionTemplate = template;
            editor.Connections = new[] { "Replacement" };
            await WaitForAsync(() => editor.ConnectionsHost?.ContainerFromIndex(0) is ConnectionContainer
                { Connection: LineConnection { Text: "Replacement" } }, "Connection template with a replaced model source");
            Console.WriteLine("PASS connection source, explicit containers, model template and replacement");
        }
        finally
        {
            if (disconnectObserver != null)
                BaseConnection.RemoveDisconnectHandler(Host, disconnectObserver);
            Host.Children.Remove(editor);
            Editor.IsHitTestVisible = wasHitTestVisible;
        }

        static LineConnection MakeLine(string label) => new()
        {
            Source = new Point(16, 40),
            Target = new Point(160, 40),
            SourceOffsetMode = ConnectionOffsetMode.None,
            TargetOffsetMode = ConnectionOffsetMode.None,
            ArrowEnds = ArrowHeadEnds.None,
            Stroke = new SolidColorBrush(Colors.Navy),
            StrokeDashArray = new DoubleCollection { 2, 1 },
            StrokeDashOffset = 1,
            StrokeEndLineCap = PenLineCap.Round,
            OutlineBrush = new SolidColorBrush(Colors.SteelBlue),
            OutlineThickness = 2,
            Text = label,
            TextBackground = new SolidColorBrush(Colors.White),
            TextPadding = new Thickness(5, 2, 5, 2),
            FontSize = 14,
            Foreground = new SolidColorBrush(Colors.Black),
            DataContext = label,
        };
    }
}

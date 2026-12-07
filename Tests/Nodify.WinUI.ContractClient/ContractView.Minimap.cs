using System.Collections.ObjectModel;
using System.Numerics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Nodify;
using Nodify.Events;
using Nodify.Interactivity;
using Windows.Foundation;
using Windows.Win32.UI.Input.KeyboardAndMouse;
using ItemContainer = Nodify.ItemContainer;

namespace ContractClient;

public sealed partial class ContractView
{
    private async Task VerifyMinimapAsync(Window window, bool nativeInput)
    {
        var editor = new NodifyEditor
        {
            Width = 190,
            Height = 140,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
        };
        var model = new NodeViewModel { Location = new Point(-90, -40) };
        var second = new MinimapItem { Location = new Point(80, 65), Width = 60, Height = 24 };
        var items = new ObservableCollection<object> { model, second };
        var stroke = new SolidColorBrush(Microsoft.UI.Colors.Orange);
        var viewportStyle = new Style(typeof(Rectangle));
        viewportStyle.Setters.Add(new Setter(Shape.StrokeProperty, stroke));
        var minimap = new Minimap
        {
            Width = 132,
            Height = 140,
            Margin = new Thickness(192, 0, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            InputGestures = new EditorGestures.MinimapGestures(),
            ItemLocationMemberPath = nameof(NodeViewModel.Location),
            ItemTemplate = (DataTemplate)XamlReader.Load("""
                <DataTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
                    <Border Width="40"
                            Height="20" />
                </DataTemplate>
                """),
            ItemsSource = items,
            ViewportStyle = viewportStyle,
        };
        minimap.SetBinding(Minimap.ViewportLocationProperty, new Binding
        {
            Source = editor,
            Path = new PropertyPath(nameof(NodifyEditor.ViewportLocation)),
            Mode = BindingMode.TwoWay,
        });
        minimap.SetBinding(Minimap.ViewportSizeProperty, new Binding
        {
            Source = editor,
            Path = new PropertyPath(nameof(NodifyEditor.ViewportSize)),
        });
        editor.Items.Add(new ItemContainer { Location = model.Location, Width = 40, Height = 20 });
        editor.Items.Add(new ItemContainer { Location = second.Location, Width = 60, Height = 24 });
        var scene = new Grid { UseLayoutRounding = false };
        scene.Children.Add(editor);
        scene.Children.Add(minimap);
        Canvas.SetZIndex(scene, 1);
        Host.Children.Add(scene);
        bool oldAllowCancel = Minimap.AllowPanningCancellation;
        bool oldToggle = MinimapState.EnableToggledPanningMode;

        try
        {
            var itemBounds = new Rect(-90, -40, 230, 129);
            try
            {
                await WaitForAsync(() => minimap.ItemsExtent == itemBounds && minimap.ViewportSize.Width > 0,
                    "Measure generated and own minimap containers");
            }
            catch (TimeoutException exception)
            {
                var container = minimap.ContainerFromItem(model) as MinimapItem;
                throw new InvalidOperationException(
                    $"Minimap extent={minimap.ItemsExtent}, viewport={minimap.ViewportSize}, panel={minimap.ItemsPanelRoot?.GetType().Name}, " +
                    $"generated location={container?.Location}, generated size={container?.DesiredSize}, own size={second.DesiredSize}.", exception);
            }
            var panel = FindVisual<MinimapPanel>(minimap, _ => true);
            var viewport = FindVisual<Rectangle>(minimap, element => element.Name == "PART_Viewport");
            var generated = (MinimapItem)minimap.ContainerFromItem(model);
            Require(minimap.Extent == itemBounds && generated.Location == model.Location &&
                ReferenceEquals(minimap.ContainerFromItem(second), second), "Minimap extent or item container generation is wrong.");
            CheckPoint(generated.TransformToVisual(panel).TransformPoint(default), 0, 0, "Negative minimap item position");
            CheckPoint(second.TransformToVisual(panel).TransformPoint(default), 170, 105, "Second minimap item position");
            Require(ReferenceEquals(viewport.Stroke, stroke) && viewport.Width == editor.ViewportSize.Width &&
                viewport.Height == editor.ViewportSize.Height, "The custom viewport style or size was not applied.");

            model.Location = new Point(-100, -50);
            await WaitForAsync(() => minimap.ItemsExtent == new Rect(-100, -50, 240, 139), "Minimap model location update");
            generated.Location = new Point(-90, -40);
            await WaitForAsync(() => model.Location == generated.Location && minimap.Extent == itemBounds,
                "Minimap two-way container binding");

            editor.ViewportLocation = new Point(-120, -80);
            await WaitForAsync(() => minimap.ViewportLocation == editor.ViewportLocation, "Editor to minimap location");
            Require(minimap.Extent == itemBounds, "A minimap with ResizeToViewport off followed the viewport extent.");
            minimap.ResizeToViewport = true;
            await WaitForAsync(() => minimap.Extent == new Rect(-120, -80, 260, 169), "Minimap expands on ResizeToViewport");
            CheckPoint(generated.TransformToVisual(panel).TransformPoint(default), 30, 40, "Minimap item in expanded extent");
            Require(Canvas.GetLeft(viewport) == 0 && Canvas.GetTop(viewport) == 0, "Expanded viewport rectangle position is wrong.");
            minimap.ResizeToViewport = false;
            await WaitForAsync(() => minimap.Extent == itemBounds, "Minimap returns to the items extent");

            var zooms = new List<ZoomEventArgs>();
            Minimap.AddZoomHandler(scene, (_, e) =>
            {
                Require(ReferenceEquals(e.Source, minimap), "Minimap zoom lost its original source.");
                zooms.Add(e);
                editor.ZoomAtPosition(e.Zoom, e.Location);
            });
            minimap.MaxViewportOffset = default;
            minimap.BeginPanning(new Point(120, 70));
            minimap.UpdatePanning(new Point(150, 100));
            Minimap.AllowPanningCancellation = true;
            minimap.CancelPanning();
            var centered = new Point(30 - editor.ViewportSize.Width / 2, 30 - editor.ViewportSize.Height / 2);
            await WaitForAsync(() => editor.ViewportLocation == centered, "Minimap cancelled location updates the editor");

            minimap.ZoomAtPosition(1.25, new Point(120, 70));
            await WaitForAsync(() => editor.ViewportZoom == 1.25 && minimap.ViewportSize == editor.ViewportSize,
                "Minimap zoom updates editor and reflects the changed viewport size");
            Require(zooms.Count == 1 && zooms[0].Location == new Point(30, 30),
                "Minimap zoom request did not use the graph-space center or was duplicated.");

            minimap.IsReadOnly = true;
            var beforeReadOnly = minimap.ViewportLocation;
            minimap.BeginPanning(new Point(20, 20));
            minimap.UpdatePanning(new Vector2(4, 6));
            minimap.ZoomAtPosition(2, new Point(1, 1));
            Require(minimap.ViewportLocation == beforeReadOnly && zooms.Count == 1, "ReadOnly accepted gated operations.");
            minimap.ZoomIn();
            minimap.ZoomOut();
            minimap.ResetViewport();
            await WaitForAsync(() => editor.ViewportLocation == default, "ReadOnly ResetViewport preserves the binding");
            Require(zooms.Count == 4 && zooms[^1].Zoom == 1, "ReadOnly suppressed direct ZoomIn, ZoomOut or ResetViewport.");
            minimap.IsReadOnly = false;

            var limits = new Minimap
            {
                ViewportSize = new Size(260, 180),
                ItemsExtent = new Rect(-90, -40, 230, 130),
                Extent = new Rect(-90, -40, 230, 130),
                MaxViewportOffset = new Size(10, 20),
            };
            limits.BeginPanning(new Point(999, 999));
            Require(limits.ViewportLocation == new Point(50, 70), "Larger viewport did not use the extended panning limits.");
            limits.EndPanning();
            limits.ResizeToViewport = true;
            limits.BeginPanning(new Point(999, 999));
            Require(limits.ViewportLocation == new Point(20, 20), "ResizeToViewport did not use the graph panning limits.");
            limits.EndPanning();
            Console.WriteLine("PASS minimap negative extents, item generation, bounds, viewport style, TwoWay location and zoom, read-only API");

            minimap.Template = (ControlTemplate)XamlReader.Load("""
                <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                                 xmlns:local="using:Nodify"
                                 TargetType="local:Minimap">
                    <Grid>
                        <ItemsPresenter />
                    </Grid>
                </ControlTemplate>
                """);
            minimap.ApplyTemplate();
            minimap.UpdateLayout();
            var customPanel = FindVisual<MinimapPanel>(minimap, _ => true);
            Require(!ReferenceEquals(panel, customPanel), "Unnamed ItemsPresenter reused the stale minimap layout panel.");
            minimap.ClearValue(Control.TemplateProperty);
            minimap.ApplyTemplate();
            minimap.UpdateLayout();
            panel = FindVisual<MinimapPanel>(minimap, _ => true);
            Require(!ReferenceEquals(panel, customPanel) && minimap.Extent == itemBounds,
                "Restoring the default minimap template lost its extent or item binding.");
            Console.WriteLine("PASS minimap custom unnamed ItemsPresenter and restoration of the default viewport template");

            if (nativeInput)
            {
                MinimapState.EnableToggledPanningMode = false;
                var start = NativePointer.ToScreen(window, panel, new Point(60, 35));
                var target = NativePointer.ToScreen(window, panel, new Point(150, 100));
                bool HasCapture() => minimap.PointerCaptures is { Count: > 0 };
                bool Moved() => minimap.MouseLocation.X > 120 && editor.ViewportLocation == minimap.ViewportLocation;
                Point Expected(double x, double y) => new(x + itemBounds.X - minimap.ViewportSize.Width / 2,
                    y + itemBounds.Y - minimap.ViewportSize.Height / 2);
                bool IsNear(Point actual, Point expected) => Math.Abs(actual.X - expected.X) < 3 &&
                    Math.Abs(actual.Y - expected.Y) < 3;

                await NativePointer.DragAsync(window, start, target, false, HasCapture, Moved);
                Require(IsNear(editor.ViewportLocation, Expected(150, 100)), "Native minimap drag left the editor at the wrong point.");
                await NativePointer.DragAsync(window, start, target, false, HasCapture, Moved,
                    () => NativePointer.PressKeyAsync(window, target, VIRTUAL_KEY.VK_ESCAPE, null,
                        () => !HasCapture(), "Escape cancels the minimap drag"));
                Require(IsNear(editor.ViewportLocation, Expected(60, 35)), "Minimap Escape did not restore the clicked point.");

                Minimap.AllowPanningCancellation = false;
                await NativePointer.DragAsync(window, start, target, false, HasCapture, Moved,
                    () => NativePointer.PressKeyAsync(window, target, VIRTUAL_KEY.VK_ESCAPE, null,
                        HasCapture, "Disabled minimap cancellation keeps pointer capture",
                        beforeKeyRelease: () => Task.Delay(25)));
                Require(IsNear(editor.ViewportLocation, Expected(150, 100)), "Disabled cancellation reset the minimap viewport.");

                var current = editor.ViewportLocation;
                await NativePointer.PressKeyAsync(window, target, VIRTUAL_KEY.VK_RIGHT, null,
                    () => editor.ViewportLocation == new Point(current.X + Minimap.NavigationStepSize, current.Y), "Minimap right navigation step");
                int requests = zooms.Count;
                await NativePointer.WheelAsync(window, target, () => zooms.Count == requests + 1);
                Require(zooms[^1].Zoom == Math.Pow(2, 1d / 3), "Native minimap wheel zoom factor changed.");

                minimap.IsReadOnly = true;
                requests = zooms.Count;
                int wheelEvents = 0;
                var observer = new PointerEventHandler((_, _) => wheelEvents++);
                minimap.AddHandler(UIElement.PointerWheelChangedEvent, observer, true);
                try
                {
                    await NativePointer.WheelAsync(window, target, () => wheelEvents > 0);
                    Require(zooms.Count == requests, "The read-only minimap wheel changed the zoom.");
                    await NativePointer.PressKeyAsync(window, target, VIRTUAL_KEY.VK_HOME, null,
                        () => editor.ViewportLocation == default && zooms.Count == requests + 1, "Read-only minimap keyboard Home");
                }
                finally
                {
                    minimap.RemoveHandler(UIElement.PointerWheelChangedEvent, observer);
                }
                minimap.IsReadOnly = false;

                MinimapState.EnableToggledPanningMode = true;
                await NativePointer.TogglePanAsync(window, start, target,
                    () => WaitForAsync(() => !HasCapture() && IsNear(minimap.ViewportLocation, Expected(60, 35)), "Minimap toggle start"),
                    () => WaitForAsync(() => IsNear(minimap.ViewportLocation, Expected(150, 100)), "Minimap toggled hover pan"),
                    () => WaitForAsync(() => !HasCapture() && IsNear(minimap.ViewportLocation, Expected(150, 100)), "Minimap toggle completion"),
                    middleButton: false);
                Console.WriteLine("PASS native minimap drag, cancellation, toggle, directional step, wheel and read-only keyboard reset");
            }
        }
        finally
        {
            Minimap.AllowPanningCancellation = oldAllowCancel;
            MinimapState.EnableToggledPanningMode = oldToggle;
            Host.Children.Remove(scene);
        }
    }
}

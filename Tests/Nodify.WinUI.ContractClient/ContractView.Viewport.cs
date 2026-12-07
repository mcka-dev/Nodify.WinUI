using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Nodify;
using Nodify.ContractTests;
using Nodify.Interactivity;
using Windows.Foundation;

namespace ContractClient;

public sealed partial class ContractView
{
    private async Task VerifyViewportAsync(Window window, bool nativeInput)
    {
        var editor = new NodifyEditor
        {
            Width = ViewportScenario.EditorWidth,
            Height = ViewportScenario.EditorHeight,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            Background = new SolidColorBrush(Microsoft.UI.Colors.White),
            InputGestures = new EditorGestures(),
            HorizontalScrollBarVisibility = Visibility.Visible,
            VerticalScrollBarVisibility = Visibility.Visible
        };
        Host.Children.Add(editor);
        await WaitForAsync(() => editor.IsLoaded && editor.ViewportSize.Width > 0, "Waiting for the viewport layout");
        Require(editor.ItemsExtent == new Rect(0, 0, 0, 0), $"Empty canvas extent: {editor.ItemsExtent}");

        var first = new ItemContainer
        {
            Location = ToPoint(ViewportScenario.FirstNodeLocation),
            Width = ViewportScenario.FirstNodeWidth,
            Height = ViewportScenario.FirstNodeHeight
        };
        var second = new ItemContainer
        {
            Location = ToPoint(ViewportScenario.SecondNodeLocation),
            Width = ViewportScenario.SecondNodeWidth,
            Height = ViewportScenario.SecondNodeHeight
        };
        editor.Items.Add(first);
        editor.Items.Add(second);
        await WaitForAsync(() => editor.ItemsExtent == new Rect(-100, -60, 532, 348), "Extent of both graph nodes");
        var horizontal = FindBar(editor, "PART_HorizontalScrollBar");
        var vertical = FindBar(editor, "PART_VerticalScrollBar");
        Require(horizontal.ActualWidth > 0 && vertical.ActualHeight > 0, "Scrollbar templates did not produce visible tracks.");
        editor.ViewportLocation = new Point(-120, -80);
        CheckPoint(first.TransformToVisual(editor).TransformPoint(default), 20, 20, "Negative node screen position", 1);
        CheckScrollbars(editor, first, horizontal, vertical);
        CheckZoomAndPan(editor, first);
        await CheckCameraCommandsAsync(editor);
        await CheckZoomLimitsAndBringAreaAsync(editor);
        editor.ViewportLocation = new Point(-120, -80);
        var center = first.TransformToVisual(window.Content).TransformPoint(new Point(20, 10));
        Require(VisualTreeHelper.FindElementsInHostCoordinates(center, editor).Contains(first), "Hit test missed the negative-coordinate node.");
        await CheckResizeAsync(editor);
        if (nativeInput)
        {
            editor.ViewportLocation = new Point(-120, -80);
            var click = NativePointer.ToScreen(window, first, new Point(20, 10));
            await NativePointer.ClickAsync(window, click, false, false, () => first.IsSelected);
            Console.WriteLine("PASS native click on a negative-coordinate node");
            editor.ViewportLocation = new Point(-20, -10);
            await CheckThumbDragAsync(window, editor, horizontal);
            editor.ResetViewport(animated: false);
            await CheckNativeCameraInputAsync(window, editor);
            await CheckEdgeDragAsync(window, editor, first);
            await CheckCameraGesturesAsync(window, editor);
        }

        second.Location = new Point(150, 100);
        await WaitForAsync(() => editor.ItemsExtent == new Rect(-100, -60, 282, 188), "Extent after moving a node");
        editor.Items.Remove(first);
        await WaitForAsync(() => editor.ItemsExtent == new Rect(150, 100, 32, 28), "Extent after removing a node");
        editor.Items.Clear();
        await WaitForAsync(() => editor.ItemsExtent == new Rect(0, 0, 0, 0), "Empty extent after clearing");
        Console.WriteLine("PASS canvas extents updated after moving, removing and clearing nodes");
        Host.Children.Remove(editor);
    }

    private static void CheckScrollbars(NodifyEditor editor, ItemContainer first, ScrollBar horizontal, ScrollBar vertical)
    {
        Require(editor.ExtentWidth == 552 && editor.ExtentHeight == 368, $"Unexpected scroll extent {editor.ExtentWidth}, {editor.ExtentHeight}.");
        editor.SetHorizontalOffset(30);
        CheckPoint(editor.ViewportLocation, -90, -80, "Horizontal offset");
        editor.SetVerticalOffset(20);
        editor.SetHorizontalOffset(50);
        CheckPoint(editor.ViewportLocation, -70, -60, "Successive offsets with negative origin");
        Require(editor.ExtentWidth == 552 && editor.ExtentHeight == 368, "Scroll extent changed inside an offset sequence.");
        Require(horizontal.Value == 50 && vertical.Value == 20, "Scrollbar thumbs did not follow offsets.");
        horizontal.Value = 65;
        CheckPoint(editor.ViewportLocation, -55, -60, "Scrollbar to viewport");
        CheckPoint(first.TransformToVisual(editor).TransformPoint(default), -45, 0, "Single transform after scrollbar update", 1);
        editor.ViewportLocation = new Point(-20, -10);
        Require(editor.ExtentWidth == 532 && editor.ExtentHeight == 348 && horizontal.Value == 80 && vertical.Value == 50,
            "External viewport change did not refresh the scrollbar ranges and values.");
        Console.WriteLine("PASS scroll extents and offsets, scrollbars in both directions, one visual translation");
    }

    private static void CheckZoomAndPan(NodifyEditor editor, ItemContainer first)
    {
        editor.ViewportLocation = ToPoint(ViewportScenario.InitialLocation);
        editor.ViewportZoom = 2;
        CheckPoint(editor.GetLocationInsideEditor(default, editor), -40, -20, "Existing translation after direct zoom");
        editor.ViewportLocation = new Point(-81, -41);
        CheckPoint(editor.GetLocationInsideEditor(default, editor), -81, -41, "Translation after setting location");
        editor.ViewportZoom = 1;
        editor.ViewportLocation = ToPoint(ViewportScenario.InitialLocation);
        var screen = ToPoint(ViewportScenario.AnchorOnScreen);
        var anchor = ToPoint(ViewportScenario.Anchor);
        var updates = new List<(double Zoom, Point Location)>();
        editor.ViewportUpdated += (_, _) => updates.Add((editor.ViewportZoom, editor.ViewportLocation));
        editor.ZoomAtPosition(ViewportScenario.ZoomFactor, anchor);
        Require(updates.SequenceEqual(new[] { (2d, ToPoint(ViewportScenario.InitialLocation)), (2d, ToPoint(ViewportScenario.ZoomedLocation)) }),
            $"Unexpected viewport updates during anchor zoom: {string.Join(", ", updates)}.");
        CheckPoint(editor.ViewportLocation, ViewportScenario.ZoomedLocation.X, ViewportScenario.ZoomedLocation.Y, "Anchor zoom");
        CheckPoint(editor.GetLocationInsideEditor(screen, editor), anchor.X, anchor.Y, "Fixed zoom anchor");
        CheckPoint(first.TransformToVisual(editor).TransformPoint(default), -160, -100, "Zoomed visual", 1);
        CheckPoint(editor.GetLocationInsideEditor(new Point(10, 5), first), -90, -55, "Graph coordinates from a node");
        Require(editor.ViewportSize == new Size(100, 60), $"Unexpected zoomed viewport {editor.ViewportSize}.");
        bool previous = NodifyEditor.AllowPanningCancellation;
        try
        {
            NodifyEditor.AllowPanningCancellation = true;
            editor.BeginPanning();
            editor.UpdatePanning(ToPoint(ViewportScenario.PanDelta));
            CheckPoint(editor.ViewportLocation, ViewportScenario.PannedLocation.X, ViewportScenario.PannedLocation.Y, "Graph-space panning");
            editor.CancelPanning();
            Require(!editor.IsPanning, "Cancelled pan is still active.");
            CheckPoint(editor.ViewportLocation, -20, -10, "Cancel pan");
        }
        finally
        {
            NodifyEditor.AllowPanningCancellation = previous;
        }
        editor.LineRight();
        editor.PageDown();
        CheckPoint(editor.ViewportLocation, 10, 50, "Line and page at 200%");
        editor.LineLeft();
        editor.PageUp();
        CheckPoint(editor.ViewportLocation, -20, -10, "Reverse line and page");
        Console.WriteLine("PASS zoom anchor, visual and graph coordinates, cancel pan, line and page scrolling");
    }

    private static async Task CheckCameraCommandsAsync(NodifyEditor editor)
    {
        editor.ResetViewport(animated: false);
        editor.FitToScreen(new Rect(-50, -30, 100, 60));
        Require(Math.Abs(editor.ViewportZoom - 1) < 0.0001, $"Unexpected fit zoom {editor.ViewportZoom}");
        CheckPoint(editor.ViewportLocation, -100, -60, "Fit area with default margin");
        var completed = 0;
        editor.BringIntoView(new Point(30, 20), animated: true, onFinish: () => completed++);
        await WaitForAsync(() => completed == 1, "Completion of animated BringIntoView");
        Require(!editor.IsPanning && !editor.DisableZooming && !editor.DisablePanning, "Animated camera retained its input lock.");
        CheckPoint(editor.ViewportLocation, -70, -40, "Center after animated BringIntoView");
        editor.ResetViewport(animated: false);
        CheckPoint(editor.ViewportLocation, 0, 0, "Reset camera");
        Console.WriteLine("PASS fit, animated centering, completion callback and reset");
    }

    private static async Task CheckNativeCameraInputAsync(Window window, NodifyEditor editor)
    {
        var from = new Point(60, 45);
        var to = new Point(84, 55);
        var start = NativePointer.ToScreen(window, editor, from);
        var end = NativePointer.ToScreen(window, editor, to);
        await NativePointer.DragAsync(window, start, end, true, () => editor.IsPanning, () => editor.ViewportLocation.X < -10);
        CheckPoint(editor.ViewportLocation, -24, -10, "Middle-button drag", 1.5);
        var anchor = editor.GetLocationInsideEditor(from, editor);
        await NativePointer.WheelAsync(window, start, () => editor.ViewportZoom > 1);
        Require(Math.Abs(editor.ViewportZoom - Math.Pow(2, 1d / 3)) < 0.0001, "Wheel zoom factor differs from WPF.");
        CheckPoint(editor.GetLocationInsideEditor(from, editor), anchor.X, anchor.Y, "Wheel zoom anchor", 1.5);
        editor.ActualGestures.Editor.PanWithMouseWheel = true;
        var before = editor.ViewportLocation;
        await NativePointer.WheelAsync(window, start, () => editor.ViewportLocation.Y < before.Y - 1);
        CheckPoint(editor.ViewportLocation, before.X, before.Y - 60 / editor.ViewportZoom, "Wheel pan", 0.001);
        Console.WriteLine("PASS native middle-button pan, pointer-anchored wheel zoom and wheel scrolling");
    }

    private static async Task CheckThumbDragAsync(Window window, NodifyEditor editor, ScrollBar horizontal)
    {
        horizontal.IndicatorMode = ScrollingIndicatorMode.MouseIndicator;
        horizontal.UpdateLayout();
        var thumb = FindVisual<Thumb>(horizontal, t => t.ActualWidth > 0 && t.ActualHeight > 0);
        bool dragging = false;
        thumb.DragStarted += (_, _) => dragging = true;
        thumb.DragCompleted += (_, _) => dragging = false;
        var center = new Point(thumb.ActualWidth / 2, thumb.ActualHeight / 2);
        var start = NativePointer.ToScreen(window, thumb, center);
        var end = NativePointer.ToScreen(window, thumb, new Point(center.X + 16, center.Y));
        var previousOffset = editor.HorizontalOffset;
        await NativePointer.DragAsync(window, start, end, false, () => dragging, () => editor.HorizontalOffset > previousOffset + 1);
        CheckPoint(editor.ViewportLocation, editor.ItemsExtent.X + horizontal.Value, -10, "Native scrollbar thumb", 0.001);
        Console.WriteLine("PASS native horizontal scrollbar thumb drag");
    }

    private static async Task CheckResizeAsync(NodifyEditor editor)
    {
        editor.ViewportZoom = 2;
        editor.ViewportLocation = new Point(-120, -80);
        editor.Width = 240;
        editor.Height = 160;
        await WaitForAsync(() => editor.ViewportSize == new Size(120, 80), "Resizing a zoomed viewport");
        CheckPoint(editor.ViewportLocation, -120, -80, "Resize preserves graph origin");
        editor.Width = ViewportScenario.EditorWidth;
        editor.Height = ViewportScenario.EditorHeight;
        await WaitForAsync(() => editor.ViewportSize == new Size(100, 60), "Restoring the viewport size");
        editor.ResetViewport(animated: false);
        Console.WriteLine("PASS zoomed viewport resize and negative-coordinate node hit testing");
    }

    private static async Task CheckEdgeDragAsync(Window window, NodifyEditor editor, ItemContainer first)
    {
        editor.ViewportZoom = 2;
        editor.ViewportLocation = new Point(-120, -80);
        var initial = first.Location;
        var origin = editor.ViewportLocation;
        var start = NativePointer.ToScreen(window, first, new Point(20, 10));
        var end = NativePointer.ToScreen(window, editor, new Point(190, 60));
        editor.AutoPanSpeed = 4;
        await NativePointer.DragAsync(window, start, end, false, () => first.PointerCaptures?.Count > 0,
            () => editor.ViewportLocation.X >= origin.X + 3);
        var stopped = editor.ViewportLocation;
        Require(first.Location.X > initial.X && first.Location.Y == initial.Y, "Edge drag did not move the item in graph space.");
        await Task.Delay(100);
        CheckPoint(editor.ViewportLocation, stopped.X, origin.Y, "Edge pan stopped after release");
        first.Location = initial;
        Console.WriteLine("PASS zoomed viewport resize, native stationary edge drag and auto-pan stop on release");
    }

    private static ScrollBar FindBar(DependencyObject root, string name) =>
        FindVisual<ScrollBar>(root, bar => bar.Name == name);

    private static T FindVisual<T>(DependencyObject root, Predicate<T> match) where T : FrameworkElement =>
        FindVisualOrNull(root, match) ?? throw new InvalidOperationException($"Missing {typeof(T).Name} in {root.GetType().Name}.");

    private static T? FindVisualOrNull<T>(DependencyObject root, Predicate<T> match) where T : FrameworkElement
    {
        var stack = new Stack<DependencyObject>();
        stack.Push(root);
        while (stack.TryPop(out var element))
        {
            if (element is T candidate && match(candidate))
                return candidate;
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(element); i++)
                stack.Push(VisualTreeHelper.GetChild(element, i));
        }
        return null;
    }

    private static void CheckPoint(Point actual, double x, double y, string operation, double tolerance = 0.001)
        => Require(Math.Abs(actual.X - x) <= tolerance && Math.Abs(actual.Y - y) <= tolerance,
            $"{operation}: expected ({x}, {y}), got {actual}.");
}

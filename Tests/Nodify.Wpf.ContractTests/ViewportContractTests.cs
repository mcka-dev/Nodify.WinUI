using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Threading;
using Xunit;
using static Nodify.ContractTests.ViewportScenario;

namespace Nodify.Wpf.ContractTests;

public sealed class ViewportContractTests
{
    [Fact]
    public Task ExtentAndGraphCoordinatesFollowArrangedItems() => StaThread.Run(() =>
    {
        var editor = CreateEditor();
        Assert.Equal(new Rect(-100, -60, 532, 348), editor.ItemsExtent);
        var first = (ItemContainer)editor.Items[0];
        Assert.Equal(FirstNodeLocation.ToWpfPoint(), editor.GetLocationInsideEditor(new Point(), first));
        editor.Items.RemoveAt(1);
        editor.UpdateLayout();
        Assert.Equal(new Rect(FirstNodeLocation.ToWpfPoint(), first.RenderSize), editor.ItemsExtent);
        editor.Items.Clear();
        editor.UpdateLayout();
        Assert.Equal(new Rect(0, 0, 0, 0), editor.ItemsExtent);
    });

    [Fact]
    public Task ZoomAtGraphPointUsesActualClampedFactor() => StaThread.Run(() =>
    {
        var editor = CreateEditor();
        editor.ViewportLocation = InitialLocation.ToWpfPoint();
        Point anchor = Anchor.ToWpfPoint();
        Point screen = AnchorOnScreen.ToWpfPoint();
        Assert.Equal(anchor, editor.GetLocationInsideEditor(screen, editor));

        var changes = new List<(double Zoom, Point Location)>();
        editor.ViewportUpdated += (_, _) => changes.Add((editor.ViewportZoom, editor.ViewportLocation));
        editor.ZoomAtPosition(ZoomFactor, anchor);
        Assert.Equal([(2d, InitialLocation.ToWpfPoint()), (2d, ZoomedLocation.ToWpfPoint())], changes);
        Assert.Equal(new Size(100, 60), editor.ViewportSize);
        Assert.Equal(screen, editor.ViewportTransform.Transform(anchor));
        Assert.Equal(anchor, editor.GetLocationInsideEditor(screen, editor));
        editor.DisableZooming = true;
        editor.ZoomAtPosition(0.5, anchor);
        Assert.Equal(2, changes.Count);
    });

    [Fact]
    public Task DirectZoomAtNonzeroOriginRetainsPreviousScreenTranslation() => StaThread.Run(() =>
    {
        var editor = CreateEditor();
        editor.ViewportLocation = InitialLocation.ToWpfPoint();
        editor.ViewportZoom = 2;
        Assert.Equal(InitialLocation.ToWpfPoint(), editor.ViewportLocation);
        Assert.Equal(new Point(80, 40), editor.ViewportTransform.Transform(new Point()));
        Assert.Equal(new Point(-40, -20), editor.GetLocationInsideEditor(new Point(), editor));
        editor.ViewportLocation = new Point(-81, -41);
        Assert.Equal(new Point(162, 82), editor.ViewportTransform.Transform(new Point()));
        Assert.Equal(editor.ViewportLocation, editor.GetLocationInsideEditor(new Point(), editor));
    });

    [Fact]
    public Task CoercionRestoresRequestedValuesAfterLimitsRelax() => StaThread.Run(() =>
    {
        var editor = CreateEditor();
        editor.MaxViewportZoom = 4;
        editor.ViewportZoom = 3;
        editor.MinViewportZoom = 5;
        Assert.Equal(5d, editor.MaxViewportZoom);
        Assert.Equal(5d, editor.ViewportZoom);
        editor.MinViewportZoom = 0;
        Assert.Equal(0.1, editor.MinViewportZoom);
        Assert.Equal(4d, editor.MaxViewportZoom);
        Assert.Equal(3d, editor.ViewportZoom);
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task PanSubtractsGraphDeltaAndHonorsCancellation(bool allowCancellation) => StaThread.Run(() =>
    {
        var editor = CreateEditor();
        bool previous = NodifyEditor.AllowPanningCancellation;
        try
        {
            NodifyEditor.AllowPanningCancellation = allowCancellation;
            editor.BeginPanning(ZoomedLocation.ToWpfPoint());
            editor.BeginPanning(new Point(999, 999));
            Assert.True(editor.IsPanning);
            editor.UpdatePanning(new Vector(PanDelta.X, PanDelta.Y));
            Assert.Equal(PannedLocation.ToWpfPoint(), editor.ViewportLocation);
            editor.CancelPanning();
            Assert.False(editor.IsPanning);
            Assert.Equal((allowCancellation ? ZoomedLocation : PannedLocation).ToWpfPoint(), editor.ViewportLocation);
            editor.BeginPanning(ZoomedLocation.ToWpfPoint());
            editor.UpdatePanning(new Vector(PanDelta.X, PanDelta.Y));
            editor.EndPanning();
            Assert.False(editor.IsPanning);
            Assert.Equal(PannedLocation.ToWpfPoint(), editor.ViewportLocation);
        }
        finally
        {
            NodifyEditor.AllowPanningCancellation = previous;
        }
    });

    [Fact]
    public Task ResizeUpdatesViewportSizeWithoutMovingItsOrigin() => StaThread.Run(() =>
    {
        var editor = CreateEditor();
        editor.ZoomAtPosition(2, new Point());
        editor.ViewportLocation = InitialLocation.ToWpfPoint();
        var size = new Size(360, 240);
        editor.Measure(size);
        editor.Arrange(new Rect(size));
        editor.UpdateLayout();
        Assert.Equal(new Size(180, 120), editor.ViewportSize);
        Assert.Equal(InitialLocation.ToWpfPoint(), editor.ViewportLocation);
        Assert.Equal(InitialLocation.ToWpfPoint(), editor.GetLocationInsideEditor(new Point(), editor));
    });

    [Fact]
    public Task FitToScreenUsesArrangedItemsAndMargin() => StaThread.Run(() =>
    {
        var editor = CreateEditor();
        editor.FitToScreen();
        // The 532 x 348 graph with 30 DIP on each side is constrained by its height.
        Assert.Equal(120d / 408, editor.ViewportZoom, 10);
        Point center = editor.GetLocationInsideEditor(new Point(EditorWidth / 2, EditorHeight / 2), editor);
        Assert.Equal(166d, center.X, 9);
        Assert.Equal(114d, center.Y, 9);
    });

    [Fact]
    public Task FitBringAndResetUseGraphSpaceViewportSize() => StaThread.Run(() =>
    {
        var editor = CreateEditor();
        editor.ViewportZoom = 2;
        editor.FitToScreen(new Rect(-100, -20, 140, 60));
        Assert.Equal(1d, editor.ViewportZoom);
        Assert.Equal(new Point(-130, -50), editor.ViewportLocation);
        int completed = 0;
        editor.BringIntoView(new Point(50, -20), animated: false, () => completed++);
        Assert.Equal(new Point(-50, -80), editor.ViewportLocation);
        editor.ResetViewport(animated: false, () => completed++);
        Assert.Equal(new Point(), editor.ViewportLocation);
        Assert.Equal(1d, editor.ViewportZoom);
        Assert.Equal(2, completed);
    });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public Task OnlyAnotherAnimationReplacesAnActiveBringIntoView(bool secondAnimated) => StaThread.Run(() =>
    {
        var editor = CreateEditor();
        using var source = new HwndSource(new HwndSourceParameters("Nodify viewport animation")
        {
            WindowStyle = 0,
            Width = 200,
            Height = 120
        });
        source.RootVisual = new Border { Width = EditorWidth, Height = EditorHeight, Child = editor };
        editor.UpdateLayout();
        editor.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
        editor.DisablePanning = true;
        editor.DisableZooming = true;
        var completions = new List<string>();
        var frame = new DispatcherFrame();
        var timeout = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
        timeout.Tick += (_, _) => frame.Continue = false;
        timeout.Start();
        try
        {
            var firstTarget = new Point(230, 160);
            var secondTarget = new Point(140, 90);
            var destination = new Point(secondTarget.X - editor.ViewportSize.Width / 2, secondTarget.Y - editor.ViewportSize.Height / 2);
            editor.BringIntoView(firstTarget, onFinish: () =>
            {
                completions.Add("first");
                frame.Continue = false;
            });
            editor.BringIntoView(secondTarget, secondAnimated, () =>
            {
                completions.Add("second");
                if (secondAnimated)
                    frame.Continue = false;
            });
            Assert.True(editor.IsPanning);
            Assert.True(editor.DisablePanning);
            Assert.True(editor.DisableZooming);
            if (!secondAnimated)
                Assert.Equal(["second"], completions);
            Dispatcher.PushFrame(frame);
            string[] expectedCallbacks = secondAnimated ? ["second"] : ["second", "first"];
            Assert.Equal(expectedCallbacks, completions);
            Assert.False(editor.IsPanning);
            Assert.False(editor.DisablePanning);
            Assert.False(editor.DisableZooming);
            if (secondAnimated)
                Assert.Equal(destination, editor.ViewportLocation);
        }
        finally
        {
            timeout.Stop();
        }
    });

    [Fact]
    public Task NaNScrollOffsetPropagatesToGraphCoordinateAndFiniteOffsetRecovers() => StaThread.Run(() =>
    {
        var editor = CreateEditor();
        var scroll = (IScrollInfo)editor;
        scroll.ScrollOwner = new ScrollViewer();
        editor.ViewportLocation = new Point(-120, -80);
        scroll.SetHorizontalOffset(double.NaN);
        Assert.True(double.IsNaN(scroll.HorizontalOffset));
        Assert.True(double.IsNaN(editor.ViewportLocation.X));
        Assert.Equal(-80, editor.ViewportLocation.Y);
        scroll.SetHorizontalOffset(30);
        Assert.Equal(30, scroll.HorizontalOffset);
        Assert.Equal(new Point(-90, -80), editor.ViewportLocation);
    });

    [Fact]
    public Task ScrollingUsesUnionExtentStableOriginAndZoomedLineAndPageSteps() => StaThread.Run(() =>
    {
        var editor = CreateEditor();
        var scroll = (IScrollInfo)editor;
        scroll.ScrollOwner = new ScrollViewer();
        editor.ViewportLocation = new Point(-120, -80);
        Assert.Equal(new Size(552, 368), new Size(scroll.ExtentWidth, scroll.ExtentHeight));
        Assert.Equal(0d, scroll.HorizontalOffset);
        Assert.Equal(0d, scroll.VerticalOffset);
        scroll.SetHorizontalOffset(30);
        Assert.Equal(new Point(-90, -80), editor.ViewportLocation);
        scroll.SetVerticalOffset(20);
        Assert.Equal(new Point(-90, -60), editor.ViewportLocation);
        scroll.SetHorizontalOffset(50);
        Assert.Equal(new Point(-70, -60), editor.ViewportLocation);
        scroll.SetHorizontalOffset(double.PositiveInfinity);
        Assert.Equal(new Point(-120, -60), editor.ViewportLocation);

        editor.ViewportZoom = 2;
        editor.ViewportLocation = new Point(-20, -10);
        Assert.Equal(new Size(532, 348), new Size(scroll.ExtentWidth, scroll.ExtentHeight));
        Assert.Equal(80d, scroll.HorizontalOffset);
        Assert.Equal(50d, scroll.VerticalOffset);
        scroll.LineRight();
        scroll.MouseWheelDown();
        Assert.Equal(new Point(10, 20), editor.ViewportLocation);
        scroll.PageLeft();
        scroll.PageUp();
        Assert.Equal(new Point(-90, -40), editor.ViewportLocation);
    });

    private static NodifyEditor CreateEditor()
    {
        var editor = new NodifyEditor { DisableAutoPanning = true };
        editor.Items.Add(new ItemContainer(editor)
        {
            Location = FirstNodeLocation.ToWpfPoint(),
            Width = FirstNodeWidth,
            Height = FirstNodeHeight
        });
        editor.Items.Add(new ItemContainer(editor)
        {
            Location = SecondNodeLocation.ToWpfPoint(),
            Width = SecondNodeWidth,
            Height = SecondNodeHeight
        });
        var size = new Size(EditorWidth, EditorHeight);
        editor.Measure(size);
        editor.Arrange(new Rect(size));
        editor.UpdateLayout();
        return editor;
    }
}

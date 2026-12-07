using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using Nodify.Events;
using Xunit;

namespace Nodify.Wpf.ContractTests;

public sealed class MinimapContractTests
{
    [Fact]
    public Task MeasuresNegativeItemsAndExpandsOnlyWhenRequested() => StaThread.Run(() =>
    {
        using var source = new HwndSource(new HwndSourceParameters("Nodify minimap contract") { Width = 260, Height = 190 });
        var minimap = new Minimap
        {
            Width = 200,
            Height = 150,
            ViewportLocation = new Point(-120, -80),
            ViewportSize = new Size(260, 180),
        };
        var first = new MinimapItem { Location = new Point(-90, -40), Width = 40, Height = 20 };
        var second = new MinimapItem { Location = new Point(80, 65), Width = 60, Height = 24 };
        minimap.Items.Add(first);
        minimap.Items.Add(second);
        source.RootVisual = minimap;
        minimap.UpdateLayout();
        var panel = Assert.IsAssignableFrom<Panel>(minimap.Template.FindName("PART_ItemsHost", minimap));

        Assert.Equal(new Rect(-90, -40, 230, 129), minimap.ItemsExtent);
        Assert.Equal(minimap.ItemsExtent, minimap.Extent);
        Assert.Equal(new Point(), first.TranslatePoint(default, panel));
        Assert.Equal(new Point(170, 105), second.TranslatePoint(default, panel));

        minimap.ResizeToViewport = true;
        panel.InvalidateMeasure();
        minimap.UpdateLayout();
        Assert.Equal(new Rect(-120, -80, 260, 180), minimap.Extent);
        Assert.Equal(new Point(30, 40), first.TranslatePoint(default, panel));

        first.Location = new Point(-160, -100);
        minimap.UpdateLayout();
        Assert.Equal(new Rect(-160, -100, 300, 189), minimap.ItemsExtent);
        Assert.Equal(new Rect(-160, -100, 300, 200), minimap.Extent);

        minimap.Items.Clear();
        minimap.UpdateLayout();
        Assert.Equal(new Rect(), minimap.ItemsExtent);
        Assert.Equal(new Rect(-120, -80, 260, 180), minimap.Extent);
    });

    [Fact]
    public Task PanningUsesTheInitialClickAndClampsAgainstTheCorrectExtent() => StaThread.Run(() =>
    {
        var minimap = new Minimap
        {
            ViewportLocation = new Point(9, 7),
            ViewportSize = new Size(260, 180),
            Extent = new Rect(-90, -40, 230, 130),
            ItemsExtent = new Rect(-90, -40, 230, 130),
            MaxViewportOffset = new Size(10, 20),
        };
        bool oldAllowCancel = Minimap.AllowPanningCancellation;
        try
        {
            Minimap.AllowPanningCancellation = true;
            minimap.BeginPanning(new Point(110, 75));
            Assert.Equal(new Point(-110, -55), minimap.ViewportLocation);
            minimap.UpdatePanning(new Point(999, 999));
            Assert.Equal(new Point(50, 70), minimap.ViewportLocation);
            minimap.CancelPanning();
            Assert.Equal(new Point(-110, -55), minimap.ViewportLocation);

            Minimap.AllowPanningCancellation = false;
            minimap.ResizeToViewport = true;
            minimap.BeginPanning(new Point(110, 75));
            minimap.UpdatePanning(new Point(999, 999));
            minimap.CancelPanning();
            Assert.Equal(new Point(20, 20), minimap.ViewportLocation);

            minimap.MaxViewportOffset = default;
            minimap.BeginPanning(new Point(-400, 300));
            minimap.EndPanning();
            Assert.Equal(new Point(-620, 170), minimap.ViewportLocation);
            minimap.UpdatePanning(new Vector(10, -5));
            Assert.Equal(new Point(-630, 175), minimap.ViewportLocation);
        }
        finally
        {
            Minimap.AllowPanningCancellation = oldAllowCancel;
        }
    });

    [Fact]
    public Task ZoomAndReadOnlyKeepTheDirectMethodsDistinctFromGestures() => StaThread.Run(() =>
    {
        var minimap = new Minimap
        {
            ViewportLocation = new Point(8, 6),
            ViewportSize = new Size(60, 40),
            Extent = new Rect(-90, -40, 230, 130),
            MaxViewportOffset = default,
        };
        var root = new Border { Child = minimap };
        var results = new List<(double Factor, Point Center)>();
        root.AddHandler(Minimap.ZoomEvent, new ZoomEventHandler((sender, args) =>
        {
            Assert.Same(root, sender);
            Assert.Same(minimap, args.OriginalSource);
            results.Add((args.Zoom, args.Location));
        }));

        minimap.ZoomAtPosition(1.5, new Point(130, 90));
        Assert.Equal(new Point(10, 30), minimap.ViewportLocation);
        Assert.Equal((1.5, new Point(40, 50)), Assert.Single(results));
        minimap.ResizeToViewport = true;
        minimap.ZoomAtPosition(0.7, new Point(1, 2));
        Assert.Equal(new Point(10, 30), minimap.ViewportLocation);
        Assert.Equal((0.7, new Point(40, 50)), results[^1]);

        minimap.IsReadOnly = true;
        minimap.BeginPanning(new Point(1, 2));
        minimap.UpdatePanning(new Vector(9, 6));
        minimap.ZoomAtPosition(3, new Point(1, 2));
        Assert.Equal(new Point(10, 30), minimap.ViewportLocation);
        Assert.Equal(2, results.Count);

        minimap.UpdatePanning(new Point(2, 4));
        Assert.Equal(new Point(-118, -56), minimap.ViewportLocation);
        minimap.ZoomIn();
        minimap.ZoomOut();
        Assert.Equal(Math.Pow(2, 1d / 3), results[2].Factor, 10);
        Assert.Equal(Math.Pow(2, -1d / 3), results[3].Factor, 10);
        Assert.Equal(new Point(-88, -36), results[2].Center);
        Assert.Equal(new Point(-88, -36), results[3].Center);
        minimap.ResetViewport();
        Assert.Equal(new Point(), minimap.ViewportLocation);
        Assert.Equal((1d, new Point(30, 20)), results[^1]);
        Assert.Equal(5, results.Count);
    });

    [Fact]
    public Task MissingNamedPanelRejectsTheTemplate() => StaThread.Run(() =>
    {
        var minimap = new Minimap
        {
            Template = new ControlTemplate(typeof(Minimap)) { VisualTree = new FrameworkElementFactory(typeof(Grid)) },
        };
        Assert.Contains("PART_ItemsHost", Assert.Throws<InvalidOperationException>(() => minimap.ApplyTemplate()).Message);
    });
}

using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Xunit;

namespace Nodify.Wpf.ContractTests;

public sealed class ConnectorAnchorContractTests
{
    [Fact]
    public Task UsesTheTemplatePartOrTheControlCenterAndTracksGroupDrag() => StaThread.Run(() =>
    {
        using var root = CreateRoot();
        var editor = CreateEditor();
        var plain = new Connector { IsConnected = true };
        var plainAnchor = new GraphNode();
        plain.SetBinding(Connector.AnchorProperty, new Binding(nameof(GraphNode.Location))
        {
            Source = plainAnchor,
            Mode = BindingMode.OneWayToSource
        });
        var port = CreatePort();
        var plainItem = AddItem(editor, plain, new Point(32, 16));
        var portItem = AddItem(editor, port, new Point(48, 24));
        Load(root, editor);

        Assert.Equal(new Point(39, 23), plain.Anchor);
        Assert.Equal(new Point(78, 38), port.Anchor);
        plain.Width = 22;
        editor.UpdateLayout();
        Assert.Equal(new Point(43, 23), plain.Anchor);
        Assert.Equal(new Point(43, 23), plainAnchor.Location);

        port.IsConnected = false;
        portItem.Location = new Point(60, 38);
        Assert.Equal(new Point(78, 38), port.Anchor);
        port.UpdateAnchor();
        Assert.Equal(new Point(90, 52), port.Anchor);
        portItem.Location = new Point(62, 40);
        port.IsConnected = true;
        Assert.Equal(new Point(92, 54), port.Anchor);

        editor.BeginDragging(new[] { plainItem, portItem });
        editor.UpdateDragging(new Vector(8, 12));
        Assert.Equal(new Point(62, 40), portItem.Location);
        Assert.Equal(new Point(100, 66), port.Anchor);
        Assert.Equal(new Point(51, 35), plain.Anchor);
        editor.EndDragging();
        Assert.Equal(new Point(70, 52), portItem.Location);
        Assert.Equal(new Point(100, 66), port.Anchor);

        editor.BeginDragging(new[] { plainItem, portItem });
        editor.UpdateDragging(new Vector(5, 5));
        editor.CancelDragging();
        Assert.Equal(new Point(100, 66), port.Anchor);
    });

    [Fact]
    public Task OptimizesFromTheSelectionThresholdOutsideTheZoomedSafeZone() => StaThread.Run(() =>
    {
        Assert.False(Connector.EnableOptimizations);
        Assert.Equal(100u, Connector.OptimizeMinimumSelectedItems);
        Assert.Equal(1000d, Connector.OptimizeSafeZone);
        using var root = CreateRoot();
        var editor = CreateEditor();
        var plainItem = AddItem(editor, new Connector(), new Point(32, 16));
        var port = CreatePort();
        var portItem = AddItem(editor, port, new Point(48, 24));
        Load(root, editor);

        try
        {
            Connector.EnableOptimizations = true;
            Connector.OptimizeMinimumSelectedItems = 2;
            Connector.OptimizeSafeZone = 40;
            plainItem.IsSelected = true;
            Assert.Equal(1, editor.SelectedContainersCount);
            portItem.Location = new Point(-40, 0);
            Assert.Equal(new Point(-10, 14), port.Anchor);

            portItem.IsSelected = true;
            Assert.Equal(2, editor.SelectedContainersCount);
            portItem.Location = new Point(-20, 0);
            Assert.Equal(new Point(10, 14), port.Anchor);
            portItem.Location = new Point(-21, 0);
            Assert.Equal(new Point(10, 14), port.Anchor);
            // Selection navigation can be animating the viewport in a loaded WPF editor.
            editor.BeginAnimation(NodifyEditor.ViewportLocationProperty, null);
            editor.ViewportLocation = new Point(-1, 0);
            Assert.Equal(new Point(9, 14), port.Anchor);

            portItem.Location = new Point(-100, 0);
            port.UpdateAnchor();
            Assert.Equal(new Point(-70, 14), port.Anchor);
        }
        finally
        {
            Connector.EnableOptimizations = false;
            Connector.OptimizeMinimumSelectedItems = 100;
            Connector.OptimizeSafeZone = 1000;
        }
    });

    private static NodifyEditor CreateEditor() => new()
    {
        ViewportZoom = 2,
        GridCellSize = 1,
        DisableAutoPanning = true
    };

    private static HwndSource CreateRoot() => new(new HwndSourceParameters("Nodify connector contract")
    {
        Width = 320, Height = 160, WindowStyle = 0
    });

    private static ItemContainer AddItem(NodifyEditor editor, Connector connector, Point location)
    {
        var item = new ItemContainer(editor)
        {
            Content = connector,
            Location = location,
            BorderThickness = default,
            RenderTransform = new TranslateTransform()
        };
        editor.Items.Add(item);
        return item;
    }

    private static void Load(HwndSource root, NodifyEditor editor)
    {
        root.RootVisual = editor;
        editor.UpdateLayout();
        editor.Dispatcher.Invoke(() => { }, DispatcherPriority.Loaded);
    }

    private static NodeInput CreatePort()
    {
        var thumb = new FrameworkElementFactory(typeof(Border), "PART_Connector");
        thumb.SetValue(Canvas.LeftProperty, 24d);
        thumb.SetValue(Canvas.TopProperty, 10d);
        thumb.SetValue(FrameworkElement.WidthProperty, 12d);
        thumb.SetValue(FrameworkElement.HeightProperty, 8d);
        var canvas = new FrameworkElementFactory(typeof(Canvas));
        canvas.AppendChild(thumb);
        var template = new ControlTemplate(typeof(NodeInput)) { VisualTree = canvas };
        return new NodeInput { Width = 80, Height = 32, Template = template, IsConnected = true };
    }
}

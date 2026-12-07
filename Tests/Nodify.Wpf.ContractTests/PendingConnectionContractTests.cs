using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Nodify.Events;
using Xunit;

namespace Nodify.Wpf.ContractTests;

public sealed class PendingConnectionContractTests
{
    [Fact]
    public Task PendingConnectionRoutesCommandsAndResolvesConnectorNodeAndBackground() => StaThread.Run(() =>
    {
        using var root = new HwndSource(new HwndSourceParameters("Nodify pending connection contract")
        {
            Width = 320, Height = 160, WindowStyle = 0
        });
        var editor = new NodifyEditor { DataContext = "graph", DisableAutoPanning = true };
        var source = new Connector { Width = 20, Height = 20, DataContext = "source", IsConnected = true };
        var target = new Connector { Width = 20, Height = 20, DataContext = "target", IsConnected = true };
        var sourceItem = AddItem(source, new Point(20, 20));
        AddItem(target, new Point(100, 40));
        var node = AddItem(new Border { Width = 30, Height = 34, Background = Brushes.Gray }, new Point(160, 30), "node");
        root.RootVisual = new AdornerDecorator { Child = editor };
        editor.UpdateLayout();
        editor.Dispatcher.Invoke(() => { }, DispatcherPriority.Loaded);
        var overlay = Assert.IsType<PendingConnection>(FindFirst(editor));
        overlay.ApplyTemplate();
        overlay.EnablePreview = true;
        overlay.EnableSnapping = true;
        source.UpdateAnchor();
        target.UpdateAnchor();

        var order = new List<string>();
        bool permit = true;
        bool permitCompletion = true;
        object? completion = null;
        object? localTarget = null;
        PendingConnectionEventArgs? result = null;
        source.PendingConnectionStarted += (_, e) =>
        {
            Assert.Same(source, e.OriginalSource);
            Assert.Equal("source", e.SourceConnector);
            order.Add("starting");
        };
        source.PendingConnectionCompleted += (_, e) =>
        {
            result = e;
            order.Add("completing");
        };
        editor.ConnectionStartedCommand = new RecordingCommand(_ => permit, parameter =>
        {
            Assert.Equal("source", parameter);
            order.Add("editor-start");
        });
        overlay.StartedCommand = new RecordingCommand(_ => true, parameter =>
        {
            Assert.Equal("source", parameter);
            order.Add("overlay-start");
        });
        editor.ConnectionCompletedCommand = new RecordingCommand(_ => permitCompletion, parameter =>
        {
            completion = parameter;
            order.Add("editor-complete");
        });
        overlay.CompletedCommand = new RecordingCommand(_ => true, parameter =>
        {
            localTarget = parameter;
            order.Add("overlay-complete");
        });

        source.BeginConnecting();
        Assert.True(source.IsPendingConnection);
        Assert.True(overlay.IsVisible);
        Assert.Equal(source.Anchor, overlay.SourceAnchor);
        Assert.Equal("source", overlay.PreviewTarget);
        var nearTarget = new Point(target.Anchor.X + 3, target.Anchor.Y);
        source.UpdatePendingConnection(nearTarget);
        Assert.Equal(target.Anchor, overlay.TargetAnchor);
        Assert.Equal("target", overlay.PreviewTarget);
        Assert.True(PendingConnection.GetIsOverElement(target));
        source.EndConnecting();
        Assert.Equal(("source", "target"), Assert.IsType<ValueTuple<object, object>>(completion));
        Assert.Equal("target", localTarget);
        Assert.Equal("target", overlay.Target);
        Assert.Equal(new[] { "starting", "editor-start", "overlay-start", "completing", "editor-complete", "overlay-complete" }, order);
        AssertClean();

        var background = new Point(260, 100);
        Assert.Null(source.FindConnectionTarget(background));
        source.BeginConnecting();
        source.UpdatePendingConnection(background);
        source.EndConnecting();
        Assert.Equal(("source", null), Assert.IsType<ValueTuple<object, object>>(completion));
        Assert.Null(localTarget);
        AssertClean();

        overlay.AllowOnlyConnectors = false;
        Assert.Same(node, overlay.FindConnectionTarget(new Point(174, 45)));
        Assert.Same(editor, source.FindConnectionTarget(background));
        source.BeginConnecting();
        source.UpdatePendingConnection(new Point(174, 45));
        Assert.True(PendingConnection.GetIsOverElement(node));
        source.EndConnecting();
        Assert.Equal("node", localTarget);
        Assert.False(PendingConnection.GetIsOverElement(node));
        source.BeginConnecting();
        source.UpdatePendingConnection(background);
        source.EndConnecting();
        Assert.Equal("graph", localTarget);

        try
        {
            PendingConnection.EnableHitTesting = false;
            source.BeginConnecting();
            source.UpdatePendingConnection(nearTarget);
            Assert.Equal(nearTarget, overlay.TargetAnchor);
            Assert.False(PendingConnection.GetIsOverElement(target));
            Assert.Equal("source", overlay.PreviewTarget);
            source.EndConnecting();
            Assert.Equal("target", localTarget);

            source.BeginConnecting();
            source.CancelConnecting();
            Assert.True(result?.Canceled);
            Assert.Null(overlay.Target);
            AssertClean();

            Connector.AllowPendingConnectionCancellation = false;
            source.BeginConnecting();
            source.UpdatePendingConnection(nearTarget);
            source.CancelConnecting();
            Assert.False(result?.Canceled);
            Assert.Equal("target", localTarget);
            AssertClean();
        }
        finally
        {
            Connector.AllowPendingConnectionCancellation = true;
            PendingConnection.EnableHitTesting = true;
        }

        order.Clear();
        permitCompletion = false;
        source.BeginConnecting();
        source.EndConnecting(target);
        Assert.DoesNotContain("editor-complete", order);
        Assert.Contains("overlay-complete", order);
        AssertClean();
        order.Clear();
        permit = false;
        source.BeginConnecting();
        Assert.Equal(new[] { "starting" }, order);
        AssertClean();

        int disconnected = 0;
        bool takeDisconnect = true;
        editor.DisconnectConnectorCommand = new RecordingCommand(_ => takeDisconnect, parameter =>
        {
            Assert.Equal(source.DataContext, parameter);
            disconnected++;
        });
        int localDisconnect = 0;
        source.DisconnectCommand = new RecordingCommand(_ => true, _ => localDisconnect++);
        source.RemoveConnections();
        Assert.Equal(1, disconnected);
        Assert.Equal(0, localDisconnect);
        takeDisconnect = false;
        source.RemoveConnections();
        Assert.Equal(1, localDisconnect);
        sourceItem.Content = null;

        void AssertClean()
        {
            Assert.False(source.IsPendingConnection);
            Assert.False(overlay.IsVisible);
            Assert.Null(overlay.PreviewTarget);
            Assert.False(PendingConnection.GetIsOverElement(target));
        }

        ItemContainer AddItem(FrameworkElement content, Point point, object? context = null)
        {
            var container = new ItemContainer(editor) { Content = content, Location = point, DataContext = context };
            editor.Items.Add(container);
            return container;
        }
    });

    private static PendingConnection? FindFirst(DependencyObject parent)
    {
        if (parent is PendingConnection pending)
            return pending;
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); ++i)
            if (FindFirst(VisualTreeHelper.GetChild(parent, i)) is { } child)
                return child;
        return null;
    }
}

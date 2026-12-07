using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Nodify.Playground;
using Xunit;
using Model = Nodify.Playground.NodifyEditorViewModel;
using static Nodify.ContractTests.PlaygroundScenario;

namespace Nodify.Wpf.ContractTests;

[Collection<WpfApplicationCollection>]
public sealed class PlaygroundContractTests(WpfApplicationFixture application)
{
    [Fact]
    public Task RetargetCancelRetargetCommitAndSplitPreservePortOwnership() => application.Run(() =>
    {
        var (graph, first, second, original, target) = CreateGraph();
        using var host = new HwndSource(new HwndSourceParameters("WPF Playground contract")
        {
            Width = 1000, Height = 720, WindowStyle = 0
        });
        var editor = CreateEditor(graph);
        host.RootVisual = editor;
        Layout(editor);

        var sourcePort = FindPort(editor, original);
        var targetPort = FindPort(editor, target);
        Assert.NotNull(sourcePort.Editor);
        sourcePort.UpdateAnchor();
        targetPort.UpdateAnchor();
        var anchor = original.Anchor;
        var originalEdges = graph.Connections.ToArray();
        var gesture = new PlaygroundRetargetProbe(sourcePort);
        Assert.True(gesture.CanRetarget);
        bool hitTesting = EditorSettings.Instance.EnablePendingConnectionHitTesting;
        try
        {
            EditorSettings.Instance.EnablePendingConnectionHitTesting = true;
            gesture.Begin();
            editor.MovePointer(targetPort.Anchor);
            gesture.Move();
            Assert.True(RetargetConnections.InProgress);
            Assert.True(PendingConnection.GetIsOverElement(targetPort));
            Assert.Equal(targetPort.Anchor, original.Anchor);
            gesture.Cancel();
            Assert.False(RetargetConnections.InProgress);
            Assert.False(PendingConnection.GetIsOverElement(targetPort));
            Assert.Equal(anchor, original.Anchor);
            Assert.Equal(originalEdges, graph.Connections);

            gesture.Begin();
            editor.MovePointer(targetPort.Anchor);
            gesture.Move();
            gesture.End();
            Assert.False(RetargetConnections.InProgress);
            Assert.False(PendingConnection.GetIsOverElement(targetPort));
            Assert.False(original.IsConnected);
            Assert.Equal(new[] { first, second }, graph.Connections.Select(edge => edge.Output));
            Assert.All(graph.Connections, edge => Assert.Same(target, edge.Input));

            var oldEdge = graph.Connections[0];
            var splitPoint = PointAt(Split);
            oldEdge.SplitCommand.Execute(splitPoint);
            var knot = Assert.IsType<KnotNodeViewModel>(graph.Nodes.Last());
            Assert.Equal(splitPoint, knot.Location);
            Assert.Equal(first.Node.Orientation, knot.Orientation);
            Assert.Equal(2, knot.Connector.Connections.Count);
            Assert.Contains(graph.Connections, edge => edge.Output == first && edge.Input == knot.Connector);
            Assert.Contains(graph.Connections, edge => edge.Output == knot.Connector && edge.Input == target);
            Assert.Contains(graph.Connections, edge => edge.Output == second && edge.Input == target);
            Assert.DoesNotContain(oldEdge, graph.Connections);
        }
        finally
        {
            if (RetargetConnections.InProgress)
                gesture.Cancel();
            EditorSettings.Instance.EnablePendingConnectionHitTesting = hitTesting;
        }
    });

    [Fact]
    public Task SettingsAndTemplateReplacementKeepTheGraphAndSelection() => application.Run(() =>
    {
        var (graph, first, _, _, _) = CreateGraph();
        using var host = new HwndSource(new HwndSourceParameters("WPF Playground settings")
        {
            Width = 1000, Height = 720, WindowStyle = 0
        });
        var editor = CreateEditor(graph);
        host.RootVisual = editor;
        Layout(editor);
        var port = FindPort(editor, first);
        graph.SelectedNodes.Add(first.Node);
        var nodes = graph.Nodes.ToArray();
        var connections = graph.Connections.ToArray();
        var locations = nodes.Select(node => node.Location).ToArray();
        var settings = EditorSettings.Instance;
        var displayOnTop = settings.DisplayConnectionsOnTop;
        var connectionStyle = settings.ConnectionStyle;
        try
        {
            var curve = EdgeTemplate(typeof(Connection));
            var step = EdgeTemplate(typeof(StepConnection));
            var route = new Style(typeof(NodifyEditor));
            route.Setters.Add(new Setter(NodifyEditor.ConnectionTemplateProperty, curve));
            var stepRoute = new DataTrigger
            {
                Binding = new Binding(nameof(settings.ConnectionStyle)) { Source = settings },
                Value = ConnectionStyle.Step
            };
            stepRoute.Setters.Add(new Setter(NodifyEditor.ConnectionTemplateProperty, step));
            route.Triggers.Add(stepRoute);
            editor.Style = route;
            editor.SetBinding(NodifyEditor.DisplayConnectionsOnTopProperty,
                new Binding(nameof(settings.DisplayConnectionsOnTop)) { Source = settings });
            settings.DisplayConnectionsOnTop = !displayOnTop;
            settings.ConnectionStyle = ConnectionStyle.Step;
            editor.ItemTemplate = PortTemplate(alternate: true);
            Layout(editor);
            Assert.NotSame(port, FindPort(editor, first));
            Assert.Same(step, editor.ConnectionTemplate);
            Assert.Equal(!displayOnTop, editor.DisplayConnectionsOnTop);
            Assert.Equal(nodes, graph.Nodes);
            Assert.Equal(locations, graph.Nodes.Select(node => node.Location));
            Assert.Equal(connections, graph.Connections);
            Assert.Same(first.Node, Assert.Single(graph.SelectedNodes));
        }
        finally
        {
            settings.DisplayConnectionsOnTop = displayOnTop;
            settings.ConnectionStyle = connectionStyle;
        }
    });

    [Fact]
    public Task GraphSchemaRejectsIncompatiblePortsAndKeepsEdgesThatCannotBeRewired() => application.Run(() =>
    {
        var (graph, first, second, original, target) = CreateGraph();
        var foreign = CreateGraph().Target;
        Assert.False(graph.Schema.CanAddConnection(first, second));
        Assert.False(graph.Schema.CanAddConnection(first, foreign));
        target.Shape = ConnectorShape.Square;
        Assert.False(graph.Schema.CanAddConnection(first, target));
        graph.Schema.Rewire(original, target);
        Assert.Equal(2, original.Connections.Count);
        target.Shape = ConnectorShape.Circle;
        target.MaxConnections = 1;
        graph.Schema.Rewire(original, target);
        Assert.Same(first, Assert.Single(target.Connections).Output);
        Assert.Same(second, Assert.Single(original.Connections).Output);
    });

    private static (Model Graph, ConnectorViewModel First, ConnectorViewModel Second, ConnectorViewModel Original, ConnectorViewModel Target) CreateGraph()
    {
        var graph = new Model();
        var first = AddPort(new FlowNodeViewModel(), FirstSource, output: true);
        var second = AddPort(new FlowNodeViewModel(), SecondSource, output: true);
        var original = AddPort(new FlowNodeViewModel(), OriginalTarget, output: false);
        var target = AddPort(new VerticalNodeViewModel(), NewTarget, output: false);
        Assert.True(graph.Schema.TryAddConnection(first, original));
        Assert.True(graph.Schema.TryAddConnection(second, original));
        return (graph, first, second, original, target);

        ConnectorViewModel AddPort(FlowNodeViewModel node, (double X, double Y) point, bool output)
        {
            node.Location = PointAt(point);
            var port = new ConnectorViewModel { Title = "Port" };
            (output ? node.Output : node.Input).Add(port);
            graph.Nodes.Add(node);
            return port;
        }
    }

    private static PlaygroundProbeEditor CreateEditor(Model graph)
    {
        var style = new Style(typeof(ItemContainer));
        style.Setters.Add(new Setter(ItemContainer.LocationProperty, new Binding("Location") { Mode = BindingMode.TwoWay }));
        return new PlaygroundProbeEditor
        {
            ItemsSource = graph.Nodes,
            Connections = graph.Connections,
            SelectedItems = graph.SelectedNodes,
            ItemTemplate = PortTemplate(alternate: false),
            ItemContainerStyle = style
        };
    }

    private static DataTemplate PortTemplate(bool alternate)
    {
        var port = new FrameworkElementFactory(typeof(Connector));
        var context = new PriorityBinding();
        context.Bindings.Add(new Binding("Input[0]"));
        context.Bindings.Add(new Binding("Output[0]"));
        port.SetBinding(FrameworkElement.DataContextProperty, context);
        port.SetBinding(Connector.IsConnectedProperty, new Binding(nameof(ConnectorViewModel.IsConnected)));
        port.SetBinding(Connector.AnchorProperty, new Binding(nameof(ConnectorViewModel.Anchor)) { Mode = BindingMode.OneWayToSource });
        port.SetValue(FrameworkElement.WidthProperty, alternate ? 28d : 20d);
        port.SetValue(FrameworkElement.HeightProperty, 20d);
        return new DataTemplate { VisualTree = port };
    }

    private static DataTemplate EdgeTemplate(Type type)
    {
        var edge = new FrameworkElementFactory(type);
        edge.SetBinding(BaseConnection.SourceProperty, new Binding("Output.Anchor"));
        edge.SetBinding(BaseConnection.TargetProperty, new Binding("Input.Anchor"));
        return new DataTemplate { VisualTree = edge };
    }

    private static Connector FindPort(DependencyObject root, ConnectorViewModel port)
    {
        return Descendants(root).OfType<Connector>().Single(element => ReferenceEquals(element.DataContext, port));

        static IEnumerable<DependencyObject> Descendants(DependencyObject parent)
        {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                yield return child;
                foreach (var descendant in Descendants(child))
                    yield return descendant;
            }
        }
    }

    private static void Layout(NodifyEditor editor)
    {
        editor.UpdateLayout();
        Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.Loaded);
        editor.UpdateLayout();
    }

    private static Point PointAt((double X, double Y) point) => new(point.X, point.Y);
}

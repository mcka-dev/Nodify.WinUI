using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Nodify;
using Nodify.Playground;
using Nodify.Playground.WinUI;
using Windows.Foundation;
using Windows.Win32.UI.Input.KeyboardAndMouse;
using GraphContainer = Nodify.ItemContainer;

namespace ContractClient;

public sealed partial class ContractView
{
    internal static async Task VerifyPlaygroundAsync(Window window, PlaygroundWorkspace workspace, bool nativeInput)
    {
        await VerifyPlaygroundCommandsAsync(window, workspace, nativeInput);
        var editor = workspace.GraphEditor;
        var model = workspace.Model;
        var graph = model.Graph;
        var first = ((FlowNodeViewModel)graph.Nodes[0]).Output[0];
        var second = ((FlowNodeViewModel)graph.Nodes[1]).Output[0];
        var original = ((FlowNodeViewModel)graph.Nodes[2]).Input[0];
        var target = ((FlowNodeViewModel)graph.Nodes[3]).Input[0];
        var initialEdges = graph.Connections.ToArray();
        editor.DisableAutoPanning = true;
        try
        {
            await WaitForAsync(() => PortOrNull(target) is NodeInput { IsLoaded: true, ActualWidth: > 0 } &&
                EdgeOrNull(initialEdges[0]) is { IsLoaded: true }, "Playground graph and connection templates");
        }
        catch (TimeoutException error)
        {
            throw new InvalidOperationException($"Playground {editor.ActualWidth}×{editor.ActualHeight}; items={editor.Items.Count}; " +
                $"template={editor.ItemTemplateSelector?.GetType().Name}; ports={PortOrNull(target)}; edge={EdgeOrNull(initialEdges[0])}; " +
                $"target={string.Join(", ", Describe((DependencyObject)editor.ContainerFromItem(target.Node), 14))}; " +
                $"source={string.Join(", ", Describe((DependencyObject)editor.ContainerFromItem(original.Node), 14))}", error);
        }
        var sourcePort = PortOrNull(original)!;
        var targetPort = (NodeInput)PortOrNull(target)!;
        sourcePort.UpdateAnchor();
        targetPort.UpdateAnchor();
        var originalAnchor = original.Anchor;
        Require(targetPort.Orientation == Orientation.Vertical && original.Anchor == sourcePort.Anchor &&
            target.Anchor == targetPort.Anchor && target.Anchor != originalAnchor, "The Playground port anchors or vertical input are invalid.");

        if (nativeInput)
        {
            var start = At(sourcePort.Anchor);
            var end = At(targetPort.Anchor);
            await NativePointer.RetargetPlaygroundAsync(window, start, end, () => editor.IsRetargeting, HasPreview,
                beforeCommit: () => NativePointer.PressKeyAsync(window, end, VIRTUAL_KEY.VK_ESCAPE, null,
                    () => !editor.IsRetargeting, "Playground cancel with Escape"));
            Require(graph.Connections.SequenceEqual(initialEdges) && original.DisplayAnchor == originalAnchor &&
                sourcePort.PointerCaptures?.Count is null or 0 && !PendingConnection.GetIsOverElement(targetPort),
                "Escape must restore the anchor, release capture and keep both original edges.");

            model.StickyConnections = true;
            await NativePointer.RetargetPlaygroundAsync(window, start, end, () => editor.IsRetargeting, HasPreview,
                sticky: true, beforeCommit: () =>
                {
                    if (sourcePort.PointerCaptures?.Count > 0)
                        throw new InvalidOperationException("Sticky retarget should be in hover mode after button-up.");
                    model.AlternateNodeTemplate = true;
                    return Task.CompletedTask;
                });
            Require(graph.Connections.SequenceEqual(initialEdges) && original.DisplayAnchor == original.Anchor &&
                !PendingConnection.GetIsOverElement(targetPort), "Replacing a node template must cancel sticky retarget.");
            model.AlternateNodeTemplate = false;
            model.StickyConnections = false;
            await WaitForAsync(() => PortOrNull(original) is { IsLoaded: true } port && port.Editor == editor &&
                PortOrNull(target) is { IsLoaded: true } newPort && newPort.Editor == editor, "Layout after resetting the node template");
            sourcePort = PortOrNull(original)!;
            targetPort = (NodeInput)PortOrNull(target)!;
            sourcePort.UpdateAnchor();
            targetPort.UpdateAnchor();
            await NativePointer.RetargetPlaygroundAsync(window, At(original.Anchor), At(target.Anchor),
                () => editor.IsRetargeting, HasPreview);
            Require(!PendingConnection.GetIsOverElement(targetPort) && sourcePort.PointerCaptures?.Count is null or 0,
                "Retarget must release the pointer and clear target highlighting.");
            Console.WriteLine("PASS Playground: native Ctrl+drag, Escape, sticky preview, template cancellation and commit");
        }
        else
        {
            graph.Schema.Rewire(original, target);
        }

        Require(!original.IsConnected && target.IsConnected && graph.Connections.Select(edge => edge.Output).SequenceEqual(new[] { first, second }) &&
            graph.Connections.All(edge => ReferenceEquals(edge.Input, target)), "Retarget must move both edges to the same input.");

        var route = FindVisual<ComboBox>(workspace, box => box.Name == "RouteSetting");
        route.SelectedIndex = 1;
        var splitEdge = graph.Connections[0];
        await WaitForAsync(() => EdgeOrNull(splitEdge) is LineConnection { IsLoaded: true }, "Playground straight connection template");
        var splitView = (LineConnection)EdgeOrNull(splitEdge)!;
        foreach (var (shape, color) in new[] { (ConnectorShape.Square, Microsoft.UI.Colors.MediumSlateBlue),
            (ConnectorShape.Triangle, Microsoft.UI.Colors.MediumVioletRed) })
        {
            target.Shape = shape;
            await WaitForAsync(() => splitView.Stroke is SolidColorBrush edgeBrush && edgeBrush.Color == color &&
                targetPort.BorderBrush is SolidColorBrush portBrush && portBrush.Color == color, $"WPF {shape} port and connection colors");
        }
        target.Shape = ConnectorShape.Circle;
        model.EditorSettings.AnimateConnections = true;
        await WaitForAsync(() => splitView.IsAnimatingDirectionalArrows && splitView.DirectionalArrowsCount == 3, "Animate three directional arrows");
        model.EditorSettings.AnimateConnections = false;
        var split = new Point((splitView.Source.X + splitView.Target.X) / 2, (splitView.Source.Y + splitView.Target.Y) / 2);
        if (nativeInput)
        {
            await WaitForAsync(() => splitView.ContainsPoint(split), $"Straight route to contain {split}");
            try
            {
                await NativePointer.ClickConnectionAsync(window, At(split), () => graph.Nodes.Count == 5, doubleClick: true);
            }
            catch (TimeoutException error)
            {
                var location = ((FrameworkElement)editor.ItemsPanelRoot).TransformToVisual(workspace).TransformPoint(split);
                var hits = VisualTreeHelper.FindElementsInHostCoordinates(location, workspace).Select(hit => hit.GetType().Name);
                throw new InvalidOperationException($"Playground split at {split} (client {location}) hit {string.Join(", ", hits)}.", error);
            }
        }
        else
            splitView.SplitAtLocation(split);

        var knot = graph.Nodes.OfType<KnotNodeViewModel>().Single();
        Require(Math.Abs(knot.Location.X - split.X) < 1 && Math.Abs(knot.Location.Y - split.Y) < 1 &&
            knot.Orientation == first.Node.Orientation && knot.Connector.Connections.Count == 2 &&
            graph.Connections.Any(edge => edge.Output == first && edge.Input == knot.Connector) &&
            graph.Connections.Any(edge => edge.Output == knot.Connector && edge.Input == target) &&
            graph.Connections.Any(edge => edge.Output == second && edge.Input == target) &&
            !graph.Connections.Contains(splitEdge), "Split must create one knot at the click and retain all three directed edges.");
        await WaitForAsync(() => PortOrNull(knot.Connector) is { IsLoaded: true }, "Knot template");
        Console.WriteLine("PASS Playground: split command, knot, location and direction of the resulting edges");

        var outputPort = PortOrNull(first)!;
        outputPort.BeginConnecting();
        outputPort.UpdatePendingConnection(original.Anchor);
        outputPort.EndConnecting();
        var additionalEdge = graph.Connections.Single(edge => edge.Output == first && edge.Input == original);
        if (nativeInput)
        {
            await WaitForAsync(() => EdgeOrNull(additionalEdge) is LineConnection { ConnectionGeometry: not null }, "New straight connection");
            var line = (LineConnection)EdgeOrNull(additionalEdge)!;
            var middle = new Point((line.Source.X + line.Target.X) / 2, (line.Source.Y + line.Target.Y) / 2);
            var remaining = graph.Connections.Where(edge => edge != additionalEdge).ToArray();
            await NativePointer.CutAsync(window, At(new Point(middle.X, middle.Y - 12)), At(new Point(middle.X, middle.Y + 12)),
                () => editor.IsCutting, () => CuttingLine.GetIsOverElement(line));
            Require(graph.Connections.SequenceEqual(remaining), "A cut must remove only the crossed Playground connection.");
            Console.WriteLine("PASS Playground: native cut removes only the crossed connection");
        }
        else
            additionalEdge.DisconnectCommand.Execute(null);

        var nodeIdentities = graph.Nodes.ToArray();
        var edgeIdentities = graph.Connections.ToArray();
        var locations = graph.Nodes.Select(node => node.Location).ToArray();
        graph.SelectedNodes.Add(first.Node);
        graph.SelectedConnections.Add(edgeIdentities[0]);
        var filter = FindVisual<TextBox>(workspace, box => box.Name == "SettingsFilter");
        filter.Text = "minimap";
        await WaitForAsync(() => route.Visibility == Visibility.Collapsed, "Playground settings filter");
        Require(FindVisual<CheckBox>(workspace, box => Equals(box.Content, "Show minimap")).Visibility == Visibility.Visible,
            "The matching setting must remain visible.");
        filter.Text = string.Empty;
        await WaitForAsync(() => route.Visibility == Visibility.Visible, "Resetting the Playground settings filter");
        var previousPort = PortOrNull(first);
        route.SelectedIndex = 3;
        model.AlternateNodeTemplate = true;
        model.DisplayConnectionsOnTop = true;
        model.ShowMinimap = true;
        await WaitForAsync(() => EdgeOrNull(edgeIdentities[0]) is StepConnection { IsLoaded: true } &&
            PortOrNull(first) is { IsLoaded: true } port && !ReferenceEquals(port, previousPort), "Live replacement of both visual templates");
        Require(graph.Nodes.SequenceEqual(nodeIdentities) && graph.Connections.SequenceEqual(edgeIdentities) &&
            graph.Nodes.Select(node => node.Location).SequenceEqual(locations) && editor.DisplayConnectionsOnTop &&
            graph.SelectedNodes.SequenceEqual(new[] { first.Node }) && graph.SelectedConnections.SequenceEqual(new[] { edgeIdentities[0] }),
            "Switching settings and templates must preserve graph identities, locations and selections.");
        Require(model.CommentSelectionCommand.CanExecute(null), "A node selection must enable Add comment.");
        if (nativeInput)
        {
            editor.Focus(FocusState.Programmatic);
            await NativePointer.PressKeyAsync(window, At(first.Anchor), VIRTUAL_KEY.VK_C, null,
                () => graph.Nodes.OfType<CommentNodeViewModel>().Any(), "C groups the selected nodes in a comment");
        }
        else
            model.CommentSelectionCommand.Execute(null);
        await WaitForAsync(() => FindVisualOrNull<GroupingNode>(editor, candidate => candidate.DataContext is CommentNodeViewModel) is { IsLoaded: true },
            "Playground comment template");
        Console.WriteLine("PASS Playground: settings filter, visual template replacement, selections and comments");

        var fixturePath = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", PlaygroundLoadFixture.FileName);
        var fixtureBytes = File.ReadAllBytes(fixturePath);
        Require(fixtureBytes.AsSpan().SequenceEqual(PlaygroundLoadFixture.Generate()), "The fixed-seed graph differs from its stored bytes.");
        var loadFixture = PlaygroundLoadFixture.Load();
        Require(loadFixture.Nodes.Count == PlaygroundLoadFixture.NodeCount &&
            loadFixture.Nodes.OfType<VerticalNodeViewModel>().Count() == 500 && loadFixture.Connections.Count > 0 &&
            loadFixture.Connections.All(edge => edge.Input.Connections.Contains(edge) && edge.Output.Connections.Contains(edge)),
            "The load graph must contain both orientations and all edges must be registered with both ports.");
        Console.WriteLine($"PASS Playground: saved load graph, {loadFixture.Nodes.Count} nodes and {loadFixture.Connections.Count} edges");
        if (nativeInput)
        {
            var group = FindVisual<GroupingNode>(editor, element => element.DataContext is CommentNodeViewModel);
            var comment = (CommentNodeViewModel)group.DataContext;
            var thumb = FindVisual<Thumb>(group, element => element.Name == "PART_ResizeThumb");
            editor.BringIntoView(new Point(comment.Location.X + comment.Size.Width, comment.Location.Y + comment.Size.Height), false);
            editor.UpdateLayout();
            var size = comment.Size;
            var grip = new Point(thumb.ActualWidth / 2, thumb.ActualHeight / 2);
            await NativePointer.DragAsync(window, NativePointer.ToScreen(window, thumb, grip),
                NativePointer.ToScreen(window, thumb, new Point(grip.X + 45, grip.Y + 45)), false,
                () => thumb.IsDragging, () => group.Width > size.Width && group.Height > size.Height,
                settleCursor: true);
            await WaitForAsync(() => comment.Size.Width == group.ActualWidth && comment.Size.Height == group.ActualHeight &&
                comment.Size.Width > size.Width && comment.Size.Height > size.Height, "Commit the resized comment to its model");
            var map = FindVisual<Minimap>(workspace, element => element.Name == "Map");
            double zoom = editor.ViewportZoom;
            await NativePointer.WheelAsync(window, NativePointer.ToScreen(window, map,
                new Point(map.ActualWidth / 2, map.ActualHeight / 2)), () => editor.ViewportZoom != zoom);
            Require(map.ViewportLocation == editor.ViewportLocation, "Minimap zoom must keep the graph and map synchronized.");
            Console.WriteLine("PASS Playground: native C, resizing the comment and minimap wheel zoom");
            model.ShowFrameRate = true;
            await WaitForAsync(() => model.FrameRateText.EndsWith(" FPS", StringComparison.Ordinal), "Enabled frame-rate indicator");
            model.ShowFrameRate = false;
            Require(model.FrameRateText.Length == 0, "Disabling the frame-rate indicator must reset the last reading.");
        }
        Console.WriteLine("PASS Playground: commands, settings and editor state");
        return;

        Connector? PortOrNull(ConnectorViewModel port) =>
            editor.ContainerFromItem(port.Node) is GraphContainer container
                ? FindVisualOrNull<Connector>(container, element => ReferenceEquals(element.DataContext, port))
                : null;

        BaseConnection? EdgeOrNull(ConnectionViewModel edge) =>
            FindVisualOrNull<BaseConnection>(editor, element => ReferenceEquals(element.DataContext, edge));

        System.Drawing.Point At(Point point) => NativePointer.ToScreen(window, (FrameworkElement)editor.ItemsPanelRoot, point);

        bool HasPreview() => PendingConnection.GetIsOverElement(targetPort) && original.DisplayAnchor == target.Anchor &&
            original.Anchor != original.DisplayAnchor;

        static IEnumerable<string> Describe(DependencyObject parent, int depth)
        {
            var detail = parent is ItemsControl items ? $"[{items.Items.Count}, {items.ItemsSource?.GetType().Name}]" : string.Empty;
            yield return $"{parent.GetType().Name}/{(parent as FrameworkElement)?.DataContext?.GetType().Name}{detail}";
            if (depth == 0)
                yield break;
            for (var index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
                foreach (var child in Describe(VisualTreeHelper.GetChild(parent, index), depth - 1))
                    yield return child;
        }
    }
}

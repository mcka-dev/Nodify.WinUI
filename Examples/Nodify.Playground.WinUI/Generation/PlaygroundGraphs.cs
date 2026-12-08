namespace Nodify.Playground.WinUI;

internal static class PlaygroundGraphs
{
    internal static NodifyEditorViewModel CreateExample()
    {
        var graph = new NodifyEditorViewModel();
        var first = AddPort(new FlowNodeViewModel(), "Source A", 40, 48, output: true);
        var second = AddPort(new FlowNodeViewModel(), "Source B", 40, 176, output: true);
        var original = AddPort(new FlowNodeViewModel(), "Current target", 292, 100, output: false);
        AddPort(new VerticalNodeViewModel(), "New target", 408, 244, output: false);
        graph.Schema.TryAddConnection(first, original);
        graph.Schema.TryAddConnection(second, original);
        return graph;

        ConnectorViewModel AddPort(FlowNodeViewModel node, string title, double x, double y, bool output)
        {
            node.Title = title;
            node.Location = new Point(x, y);
            var port = new ConnectorViewModel { Title = output ? "Output" : "Input" };
            (output ? node.Output : node.Input).Add(port);
            graph.Nodes.Add(node);
            return port;
        }
    }

    internal static List<NodeViewModel> GenerateNodes(NodesGeneratorSettings settings, bool performance)
    {
        if (performance)
        {
            int count = (int)settings.MinNodesCount;
            if (count == 0)
                return [];

            int columns = count / (int)Math.Sqrt(count);
            settings.NodeLocationGenerator = (_, index) => new(index % columns * 500, index / columns * 500);
            return [.. RandomNodesGenerator.GenerateNodes<FlowNodeViewModel>(settings)];
        }

        return [.. RandomNodesGenerator.GenerateNodes<FlowNodeViewModel>(settings),
            .. RandomNodesGenerator.GenerateNodes<VerticalNodeViewModel>(settings)];
    }

    internal static NodifyEditorViewModel CreateLoadFixture(uint count, int seed)
    {
        var random = new Random(seed);
        uint horizontal = (count + 1) / 2;
        int side = (int)Math.Ceiling(Math.Sqrt(count));
        var settings = new NodesGeneratorSettings(horizontal, random)
        {
            MinInputCount = 2,
            MaxInputCount = 4,
            MinOutputCount = 2,
            MaxOutputCount = 4,
            UseCustomConnectors = true
        };
        settings.NodeLocationGenerator = (_, index) => Position(index);

        var graph = new NodifyEditorViewModel();
        graph.Nodes.AddRange(RandomNodesGenerator.GenerateNodes<FlowNodeViewModel>(settings));
        settings.MinNodesCount = settings.MaxNodesCount = count - horizontal;
        settings.NodeNameGenerator = (_, index) => $"Node {index + horizontal}";
        settings.NodeLocationGenerator = (_, index) => Position(index + horizontal);
        graph.Nodes.AddRange(RandomNodesGenerator.GenerateNodes<VerticalNodeViewModel>(settings));
        Connect(graph, random);
        return graph;

        Point Position(uint index) => new((int)index % side * 480, (int)index / side * 480);
    }

    private static void Connect(NodifyEditorViewModel graph, Random random)
    {
        foreach (var edge in RandomNodesGenerator.GenerateConnections(graph.Nodes, random))
            graph.Schema.TryAddConnection(edge.Output, edge.Input);
    }
}

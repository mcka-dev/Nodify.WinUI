using System.Text.Json;

namespace Nodify.Playground.WinUI;

public static class PlaygroundLoadFixture
{
    public const int Seed = 6027;
    public const int NodeCount = 1000;
    public const string FileName = "playground-1000.json";

    public static NodifyEditorViewModel Load()
    {
        using var stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "Fixtures", FileName));
        using var document = JsonDocument.Parse(stream);
        var root = document.RootElement;
        if (root.GetProperty("version").GetInt32() != 1)
            throw new InvalidDataException("Unsupported Playground fixture version.");

        var graph = new NodifyEditorViewModel();
        foreach (var item in root.GetProperty("nodes").EnumerateArray())
        {
            FlowNodeViewModel node = item[0].GetBoolean() ? new VerticalNodeViewModel() : new FlowNodeViewModel();
            node.Title = item[1].GetString();
            node.Location = new Point(item[2].GetDouble(), item[3].GetDouble());
            ReadPorts(node.Input, item[4]);
            ReadPorts(node.Output, item[5]);
            graph.Nodes.Add(node);
        }

        foreach (var edge in root.GetProperty("edges").EnumerateArray())
        {
            var source = (FlowNodeViewModel)graph.Nodes[edge[0].GetInt32()];
            var target = (FlowNodeViewModel)graph.Nodes[edge[2].GetInt32()];
            if (!graph.Schema.TryAddConnection(source.Output[edge[1].GetInt32()], target.Input[edge[3].GetInt32()]))
                throw new InvalidDataException("The Playground fixture contains an invalid edge.");
        }
        return graph;

        static void ReadPorts(ICollection<ConnectorViewModel> ports, JsonElement values)
        {
            foreach (var item in values.EnumerateArray())
            {
                ports.Add(new ConnectorViewModel
                {
                    Title = item[0].GetString(),
                    Shape = (ConnectorShape)item[1].GetInt32(),
                    MaxConnections = item[2].GetInt32()
                });
            }
        }
    }

    public static byte[] Generate()
    {
        var graph = PlaygroundGraphs.Generate(NodeCount, Seed, performance: true, connect: true, customPorts: true);
        using var stream = new MemoryStream();
        using var json = new Utf8JsonWriter(stream);
        var ids = new Dictionary<NodeViewModel, int>(graph.Nodes.Count);
        json.WriteStartObject();
        json.WriteNumber("version", 1);
        json.WriteNumber("seed", Seed);
        json.WriteStartArray("nodes");
        foreach (var node in graph.Nodes.Cast<FlowNodeViewModel>())
        {
            ids.Add(node, ids.Count);
            json.WriteStartArray();
            json.WriteBooleanValue(node is VerticalNodeViewModel);
            json.WriteStringValue(node.Title);
            json.WriteNumberValue(node.Location.X);
            json.WriteNumberValue(node.Location.Y);
            WritePorts(node.Input);
            WritePorts(node.Output);
            json.WriteEndArray();
        }
        json.WriteEndArray();
        json.WriteStartArray("edges");
        foreach (var edge in graph.Connections)
        {
            json.WriteStartArray();
            json.WriteNumberValue(ids[edge.Output.Node]);
            json.WriteNumberValue(((FlowNodeViewModel)edge.Output.Node).Output.IndexOf(edge.Output));
            json.WriteNumberValue(ids[edge.Input.Node]);
            json.WriteNumberValue(((FlowNodeViewModel)edge.Input.Node).Input.IndexOf(edge.Input));
            json.WriteEndArray();
        }
        json.WriteEndArray();
        json.WriteEndObject();
        json.Flush();
        return stream.ToArray();

        void WritePorts(IEnumerable<ConnectorViewModel> ports)
        {
            json.WriteStartArray();
            foreach (var port in ports)
            {
                json.WriteStartArray();
                json.WriteStringValue(port.Title);
                json.WriteNumberValue((int)port.Shape);
                json.WriteNumberValue(port.MaxConnections);
                json.WriteEndArray();
            }
            json.WriteEndArray();
        }
    }
}

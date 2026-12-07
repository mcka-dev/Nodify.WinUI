using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Nodify.ContractTests;
using Xunit;

namespace Nodify.Wpf.ContractTests;

internal sealed class ItemInteractionScene
{
    public GraphNode[] Nodes { get; } = ItemInteractionScenario.Origins.Select(p => new GraphNode { Location = p.ToWpfPoint() }).ToArray();
    public ObservableCollection<GraphNode> Selection { get; } = [];
    public ItemContainer[] Containers { get; }
    public NodifyEditor Editor { get; } = new() { DisableAutoPanning = true, GridCellSize = ItemInteractionScenario.GridSize };

    public ItemInteractionScene()
    {
        var style = new Style(typeof(ItemContainer));
        style.Setters.Add(new Setter(ItemContainer.LocationProperty, new Binding(nameof(GraphNode.Location))));
        style.Setters.Add(new Setter(FrameworkElement.WidthProperty, ItemInteractionScenario.NodeSize));
        style.Setters.Add(new Setter(FrameworkElement.HeightProperty, ItemInteractionScenario.NodeSize));
        Editor.ItemContainerStyle = style;
        Editor.ItemsSource = Nodes;
        var root = new Border { Child = Editor };
        var size = new Size(240, 160);
        root.Measure(size);
        root.Arrange(new Rect(size));
        root.UpdateLayout();
        Editor.SelectedItems = Selection;
        Containers = Nodes.Select(n => Assert.IsType<ItemContainer>(Editor.ItemContainerGenerator.ContainerFromItem(n))).ToArray();
        Editor.ZoomAtPosition(2, new Point());
    }

    public int[] SelectedIndices() => Selection.Select(n => Array.IndexOf(Nodes, n)).Order().ToArray();
}

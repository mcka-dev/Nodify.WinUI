using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Xunit;

namespace Nodify.Wpf.ContractTests;

internal sealed class EditorScene
{
    public NodifyEditor Editor { get; } = new() { DisableAutoPanning = true };
    public Border Root { get; }
    public GraphNode Node { get; } = new();
    public ItemContainer Container { get; }

    public EditorScene()
    {
        var style = new Style(typeof(ItemContainer));
        style.Setters.Add(new Setter(ItemContainer.LocationProperty, new Binding(nameof(GraphNode.Location))));
        Editor.ItemContainerStyle = style;
        Editor.ItemsSource = new[] { Node };
        Root = new Border { Child = Editor };
        Root.Measure(new Size(400, 300));
        Root.Arrange(new Rect(0, 0, 400, 300));
        Root.UpdateLayout();
        Container = Assert.IsType<ItemContainer>(Editor.ItemContainerGenerator.ContainerFromItem(Node));
    }
}

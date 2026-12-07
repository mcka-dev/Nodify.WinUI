using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Nodify.Shapes.Canvas;

namespace Nodify.Shapes.WinUI;

public sealed class ShapeVisualSelector : DataTemplateSelector
{
    public DataTemplate? Ellipse { get; set; }
    public DataTemplate? Rectangle { get; set; }
    public DataTemplate? Triangle { get; set; }

    protected override DataTemplate? SelectTemplateCore(object item) => item switch
    {
        EllipseViewModel => Ellipse,
        TriangleViewModel => Triangle,
        _ => Rectangle
    };

    protected override DataTemplate? SelectTemplateCore(object item, DependencyObject container) => SelectTemplateCore(item);
}

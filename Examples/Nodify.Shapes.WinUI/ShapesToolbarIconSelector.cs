using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Nodify.Shapes.Canvas;

namespace Nodify.Shapes.WinUI;

public sealed class ShapesToolbarIconSelector : DataTemplateSelector
{
    public DataTemplate? SelectIcon { get; set; }
    public DataTemplate? EllipseIcon { get; set; }
    public DataTemplate? RectangleIcon { get; set; }
    public DataTemplate? TriangleIcon { get; set; }
    public DataTemplate? LockIcon { get; set; }
    public DataTemplate? UnlockIcon { get; set; }

    protected override DataTemplate? SelectTemplateCore(object item) => item switch
    {
        CanvasTool.None => SelectIcon,
        CanvasTool.Ellipse => EllipseIcon,
        CanvasTool.Rectangle => RectangleIcon,
        CanvasTool.Triangle => TriangleIcon,
        true => LockIcon,
        false => UnlockIcon,
        _ => null
    };

    protected override DataTemplate? SelectTemplateCore(object item, DependencyObject container) =>
        SelectTemplateCore(item);
}

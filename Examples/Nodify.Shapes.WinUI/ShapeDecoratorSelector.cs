using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Nodify.Shapes.Canvas;

namespace Nodify.Shapes.WinUI;

public sealed class ShapeDecoratorSelector : DataTemplateSelector
{
    public DataTemplate? Toolbar { get; set; }
    public DataTemplate? Cursor { get; set; }

    protected override DataTemplate? SelectTemplateCore(object item) => item is ShapeToolbarViewModel ? Toolbar : Cursor;
    protected override DataTemplate? SelectTemplateCore(object item, DependencyObject container) => SelectTemplateCore(item);
}

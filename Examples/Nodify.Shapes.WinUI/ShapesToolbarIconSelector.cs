using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Nodify.Shapes.WinUI;

public sealed class ShapesToolbarIconSelector : DataTemplateSelector
{
    public DataTemplate? LockIcon { get; set; }
    public DataTemplate? UnlockIcon { get; set; }

    protected override DataTemplate? SelectTemplateCore(object item) => item switch
    {
        true => LockIcon,
        false => UnlockIcon,
        _ => null
    };

    protected override DataTemplate? SelectTemplateCore(object item, DependencyObject container) =>
        SelectTemplateCore(item);
}

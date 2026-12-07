using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Nodify.Playground.WinUI;

public sealed class NodeTemplateSelector : DataTemplateSelector
{
    public DataTemplate? Flow { get; set; }
    public DataTemplate? Vertical { get; set; }
    public DataTemplate? Knot { get; set; }
    public DataTemplate? Comment { get; set; }

    protected override DataTemplate? SelectTemplateCore(object item) => item switch
    {
        CommentNodeViewModel => Comment,
        KnotNodeViewModel => Knot,
        VerticalNodeViewModel => Vertical,
        FlowNodeViewModel => Flow,
        _ => null
    };

    protected override DataTemplate? SelectTemplateCore(object item, DependencyObject container) => SelectTemplateCore(item);
}

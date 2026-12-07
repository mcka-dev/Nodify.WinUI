using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Nodify.Workflow.Settings;

namespace Nodify.Workflow.WinUI;

public sealed class WorkflowTemplateSelector : DataTemplateSelector
{
    public DataTemplate? Keyboard { get; set; }
    public DataTemplate? Pointer { get; set; }

    protected override DataTemplate? SelectTemplateCore(object item) => item switch
    {
        KeyGestureSelectorViewModel => Keyboard,
        MouseGestureSelectorViewModel => Pointer,
        _ => null
    };

    protected override DataTemplate? SelectTemplateCore(object item, DependencyObject container) => SelectTemplateCore(item);
}

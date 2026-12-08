using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Nodify.Workflow.Settings;

namespace Nodify.Workflow.WinUI;

public sealed class SettingsPageTemplateSelector : DataTemplateSelector
{
    public DataTemplate? Bindings { get; set; }
    public DataTemplate? Categories { get; set; }

    protected override DataTemplate? SelectTemplateCore(object item) => item switch
    {
        KeybindingsSettingsViewModel => Categories,
        KeybindingsListViewModel => Bindings,
        _ => null
    };

    protected override DataTemplate? SelectTemplateCore(object item, DependencyObject container) => SelectTemplateCore(item);
}

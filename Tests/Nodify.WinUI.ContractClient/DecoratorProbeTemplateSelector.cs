using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace ContractClient;

internal sealed class DecoratorProbeTemplateSelector(object toolbarModel, DataTemplate toolbar, DataTemplate cursor) : DataTemplateSelector
{
    protected override DataTemplate SelectTemplateCore(object item) => ReferenceEquals(item, toolbarModel) ? toolbar : cursor;

    protected override DataTemplate SelectTemplateCore(object item, DependencyObject container) => SelectTemplateCore(item);
}

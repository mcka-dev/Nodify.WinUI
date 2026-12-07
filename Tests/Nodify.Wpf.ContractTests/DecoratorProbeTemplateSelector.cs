using System.Windows;
using System.Windows.Controls;

namespace Nodify.Wpf.ContractTests;

internal sealed class DecoratorProbeTemplateSelector(object toolbarModel, DataTemplate toolbar, DataTemplate cursor) : DataTemplateSelector
{
    public override DataTemplate SelectTemplate(object item, DependencyObject container) =>
        ReferenceEquals(item, toolbarModel) ? toolbar : cursor;
}

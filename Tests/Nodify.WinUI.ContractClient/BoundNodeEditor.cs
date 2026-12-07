using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;
using Nodify;

namespace ContractClient;

public sealed partial class BoundNodeEditor : NodifyEditor
{
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        if (element is ItemContainer container && item is NodeViewModel node)
        {
            container.SetBinding(ItemContainer.LocationProperty, new Binding
            {
                Source = node,
                Path = new PropertyPath(nameof(NodeViewModel.Location)),
                Mode = BindingMode.TwoWay
            });
        }
    }

    protected override void ClearContainerForItemOverride(DependencyObject element, object item)
    {
        if (element is ItemContainer container && item is NodeViewModel)
            container.ClearValue(ItemContainer.LocationProperty);
        base.ClearContainerForItemOverride(element, item);
    }
}

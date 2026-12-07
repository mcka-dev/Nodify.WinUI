using Microsoft.UI.Xaml;

namespace Nodify.Automation;

internal sealed partial class ItemContainerAutomationPeer(ItemContainer item) : GraphSelectionItemAutomationPeer(item)
{
    public override bool IsSelected => item.IsSelected;
    protected override bool IsSelectable => item.IsSelectable;
    protected override FrameworkElement? ItemsHost => item.SelectionOwner;
    protected override void ApplySelection(SelectionType type) => item.Select(type);
    protected override string GetClassNameCore() => nameof(ItemContainer);
    protected override string GetNameCore()
    {
        var name = base.GetNameCore();
        return string.IsNullOrEmpty(name) ? (item.Content as Node)?.Header as string ?? item.Content as string ?? string.Empty : name;
    }
}

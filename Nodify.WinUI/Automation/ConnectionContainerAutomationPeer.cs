using Microsoft.UI.Xaml;

namespace Nodify.Automation;

internal sealed partial class ConnectionContainerAutomationPeer(ConnectionContainer item) : GraphSelectionItemAutomationPeer(item)
{
    public override bool IsSelected => item.IsSelected;
    protected override bool IsSelectable => item.IsSelectable;
    protected override FrameworkElement? ItemsHost => item.Selector;
    protected override void ApplySelection(SelectionType type) => item.Select(type);
    protected override string GetClassNameCore() => nameof(ConnectionContainer);
    protected override string GetNameCore()
    {
        var name = base.GetNameCore();
        return string.IsNullOrEmpty(name) ? (item.Connection as BaseConnection)?.Text ?? string.Empty : name;
    }
}

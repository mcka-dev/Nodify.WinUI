using Microsoft.UI.Xaml.Automation.Peers;

namespace Nodify.Automation;

internal sealed partial class MinimapItemAutomationPeer(MinimapItem marker) : FrameworkElementAutomationPeer(marker)
{
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;
    protected override string GetClassNameCore() => nameof(MinimapItem);
}

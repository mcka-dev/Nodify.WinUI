using Microsoft.UI.Xaml.Automation.Peers;

namespace Nodify.Automation;

internal sealed partial class MinimapAutomationPeer(Minimap minimap) : FrameworkElementAutomationPeer(minimap)
{
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Pane;
    protected override string GetClassNameCore() => nameof(Minimap);
}

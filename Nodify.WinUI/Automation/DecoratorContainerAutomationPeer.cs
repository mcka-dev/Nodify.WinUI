using Microsoft.UI.Xaml.Automation.Peers;

namespace Nodify.Automation;

internal sealed partial class DecoratorContainerAutomationPeer(DecoratorContainer decorator) : FrameworkElementAutomationPeer(decorator)
{
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;
    protected override string GetClassNameCore() => nameof(DecoratorContainer);
}

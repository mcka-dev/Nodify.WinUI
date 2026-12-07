using Microsoft.UI.Xaml.Automation.Peers;
using Nodify.Automation;

namespace Nodify;

public partial class MinimapItem
{
    protected override AutomationPeer OnCreateAutomationPeer() => new MinimapItemAutomationPeer(this);
}

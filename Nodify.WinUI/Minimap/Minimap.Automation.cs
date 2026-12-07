using Microsoft.UI.Xaml.Automation.Peers;
using Nodify.Automation;

namespace Nodify;

public partial class Minimap
{
    protected override AutomationPeer OnCreateAutomationPeer() => new MinimapAutomationPeer(this);
}

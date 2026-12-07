using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml;

namespace Nodify.Automation;

internal sealed partial class ConnectionsMultiSelectorAutomationPeer(ConnectionsMultiSelector selector) : GraphSelectionAutomationPeer(selector)
{
    public override bool CanSelectMultiple => selector.CanSelectMultipleItems;
    protected override IEnumerable<FrameworkElement> SelectedElements => selector.ConnectionContainers.Where(container => container.IsSelected);
    protected override string GetClassNameCore() => nameof(ConnectionsMultiSelector);
}

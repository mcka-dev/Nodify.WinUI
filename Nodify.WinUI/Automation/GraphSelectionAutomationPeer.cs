using System.Collections.Generic;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;

namespace Nodify.Automation;

internal abstract partial class GraphSelectionAutomationPeer(FrameworkElement owner) : FrameworkElementAutomationPeer(owner), ISelectionProvider
{
    public abstract bool CanSelectMultiple { get; }
    public bool IsSelectionRequired => false;
    protected abstract IEnumerable<FrameworkElement> SelectedElements { get; }

    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.List;
    protected override object GetPatternCore(PatternInterface patternInterface) =>
        patternInterface == PatternInterface.Selection ? this : base.GetPatternCore(patternInterface);

    public IRawElementProviderSimple[] GetSelection()
    {
        var providers = new List<IRawElementProviderSimple>();
        foreach (var element in SelectedElements)
            if (CreatePeerForElement(element) is { } peer)
                providers.Add(ProviderFromPeer(peer));
        return providers.ToArray();
    }
}

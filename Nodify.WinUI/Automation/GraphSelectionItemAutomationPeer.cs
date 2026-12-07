using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;

namespace Nodify.Automation;

internal abstract partial class GraphSelectionItemAutomationPeer(Control owner) : FrameworkElementAutomationPeer(owner), ISelectionItemProvider
{
    public abstract bool IsSelected { get; }
    protected abstract bool IsSelectable { get; }
    protected abstract FrameworkElement? ItemsHost { get; }
    protected abstract void ApplySelection(SelectionType type);
    public IRawElementProviderSimple? SelectionContainer =>
        ItemsHost is { } host && CreatePeerForElement(host) is { } peer ? ProviderFromPeer(peer) : null;

    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ListItem;
    protected override object GetPatternCore(PatternInterface patternInterface) =>
        patternInterface == PatternInterface.SelectionItem && IsSelectable ? this : base.GetPatternCore(patternInterface);

    public void AddToSelection() => SetSelection(SelectionType.Append);
    public void RemoveFromSelection() => SetSelection(SelectionType.Remove);
    public void Select() => SetSelection(SelectionType.Replace);

    private void SetSelection(SelectionType type)
    {
        if (!owner.IsEnabled || !IsSelectable || ItemsHost == null)
            throw new InvalidOperationException("The graph item cannot receive a selection operation.");
        ApplySelection(type);
    }

    internal static void NotifySelectionChanged(FrameworkElement element, bool wasSelected, bool selected)
    {
        if (wasSelected == selected || FromElement(element) is not GraphSelectionItemAutomationPeer peer)
            return;
        if (ListenerExists(AutomationEvents.PropertyChanged))
            peer.RaisePropertyChangedEvent(SelectionItemPatternIdentifiers.IsSelectedProperty, wasSelected, selected);
        AutomationEvents change = selected ? AutomationEvents.SelectionItemPatternOnElementAddedToSelection
            : AutomationEvents.SelectionItemPatternOnElementRemovedFromSelection;
        if (ListenerExists(change))
            peer.RaiseAutomationEvent(change);
    }
}

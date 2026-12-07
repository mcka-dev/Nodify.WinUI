using System;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Nodify.Interactivity;
using Nodify.Automation;
using Windows.Foundation;

namespace Nodify;

public partial class ConnectionsMultiSelector : IKeyboardNavigationLayer
{
    private readonly GraphFocusHistory<ConnectionContainer> _navigationFocus = new();

    public KeyboardNavigationLayerId Id => KeyboardNavigationLayerId.Connections;
    public IKeyboardFocusTarget<UIElement>? LastFocusedElement =>
        _navigationFocus.Last is { } target && OwnsNavigationTarget(target) ? target : null;

    internal bool HasNavigationTarget => ConnectionContainers.Any(GraphFocusNavigation.CanFocus);
    internal bool HasSelectedNavigationTarget => ConnectionContainers.Any(container => container.IsSelected);

    protected override AutomationPeer OnCreateAutomationPeer() => new ConnectionsMultiSelectorAutomationPeer(this);

    public bool TryMoveFocus(FocusNavigationDirection direction)
    {
        var focus = Editor?.CurrentGraphFocus;
        var current = GetNavigationContainer(focus);
        return _navigationFocus.TryMove(current, direction, () =>
        {
            if (current != null)
                return ReferenceEquals(current, focus) ? FindNextFocusTarget(current, direction) : current;
            return GraphFocusNavigation.FindNext(GetFocusableTargets(), null, Viewport, direction);
        }, OwnsNavigationTarget, OnElementFocused);
    }

    public bool TryRestoreFocus() => _navigationFocus.TryRestore(OwnsNavigationTarget, OnElementFocused);

    public void SelectAll()
    {
        if (!CanSelectMultipleItems)
            throw new NotSupportedException("Multiple connection selection is disabled.");
        foreach (var target in ConnectionContainers.ToArray())
            if (OwnsNavigationTarget(target) && target.IsSelectable)
                target.IsSelected = true;
    }

    protected virtual ConnectionContainer? FindNextFocusTarget(ConnectionContainer current, FocusNavigationDirection direction) =>
        GraphFocusNavigation.FindNext(GetFocusableTargets(), current, Viewport, direction);

    protected virtual void OnElementFocused(IKeyboardFocusTarget<ConnectionContainer> target)
    {
        if (NodifyEditor.AutoPanOnNodeFocus)
            Editor?.BringIntoView(target.Bounds, NodifyEditor.BringIntoViewEdgeOffset);
    }

    void IKeyboardNavigationLayer.OnActivated() { }
    void IKeyboardNavigationLayer.OnDeactivated() { }

    internal ConnectionContainer? GetNavigationContainer(DependencyObject? element)
    {
        for (var parent = element; parent != null && !ReferenceEquals(parent, this); parent = VisualTreeHelper.GetParent(parent))
            if (parent is ConnectionContainer container)
                return OwnsNavigationTarget(container) ? container : null;
        return null;
    }

    internal void RememberNavigationContainer(ConnectionContainer target) => _navigationFocus.Remember(target);

    private bool OwnsNavigationTarget(ConnectionContainer target) => target.Selector == this;

    private Rect Viewport => Editor is { } editor ? new Rect(editor.ViewportLocation, editor.ViewportSize) : default;

    private ConnectionContainer[] GetFocusableTargets() => Items.Select(ContainerFromItem).OfType<ConnectionContainer>()
        .Where(GraphFocusNavigation.CanFocus).ToArray();
}

using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Nodify.Interactivity;
using Windows.Foundation;

namespace Nodify;

/// <summary>Hosts decorator containers and manages focus within their layer.</summary>
public partial class DecoratorsControl : ItemsControl, IKeyboardNavigationLayer
{
    private WeakReference<Control>? _lastFocusedElement;
    private readonly GraphFocusHistory<DecoratorContainer> _directionHistory = new();

    public DecoratorsControl()
    {
        DefaultStyleKey = typeof(DecoratorsControl);
        GotFocus += (_, args) =>
        {
            if (args.OriginalSource is Control control && FindContainer(control) is not null)
                _lastFocusedElement = new(control);
        };
    }

    public NodifyEditor? Editor { get; private set; }

    protected internal IReadOnlyCollection<DecoratorContainer> DecoratorContainers
    {
        get
        {
            var containers = new List<DecoratorContainer>(Items.Count);
            for (int i = 0; i < Items.Count; i++)
                if (ContainerFromIndex(i) is DecoratorContainer container)
                    containers.Add(container);
            return containers;
        }
    }

    public Control? LastFocusedElement =>
        _lastFocusedElement?.TryGetTarget(out var control) == true && FindContainer(control) is not null ? control : null;

    public KeyboardNavigationLayerId Id => KeyboardNavigationLayerId.Decorators;
    IKeyboardFocusTarget<UIElement>? IKeyboardNavigationLayer.LastFocusedElement => FindContainer(LastFocusedElement);
    internal bool HasNavigationTarget => DecoratorContainers.Any(GraphFocusNavigation.CanFocus);

    void IKeyboardNavigationLayer.OnActivated() { }
    void IKeyboardNavigationLayer.OnDeactivated() { }

    protected override bool IsItemItsOwnContainerOverride(object item) => item is DecoratorContainer;

    protected override DependencyObject GetContainerForItemOverride() => new DecoratorContainer(this);

    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        var container = (DecoratorContainer)element;
        container.SetOwner(this);
        if (!ReferenceEquals(container, item))
            container.UpdateGeneratedLocationBinding(item, Editor?.DecoratorLocationMemberPath);
    }

    protected override void ClearContainerForItemOverride(DependencyObject element, object item)
    {
        var container = (DecoratorContainer)element;
        if (ReferenceEquals(FindContainer(FocusedElement), container))
            Editor?.RestoreFocusFromDecoratorsLayer();
        container.UpdateGeneratedLocationBinding(null, null);
        container.SetOwner(null);
        base.ClearContainerForItemOverride(element, item);
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        for (var current = VisualTreeHelper.GetParent(this); current != null; current = VisualTreeHelper.GetParent(current))
        {
            if (current is NodifyEditor editor)
            {
                SetEditor(editor);
                break;
            }
        }
    }

    internal void SetEditor(NodifyEditor? editor)
    {
        if (ReferenceEquals(Editor, editor))
            return;

        Editor = editor;
        foreach (var container in DecoratorContainers)
            container.SetOwner(this);
        UpdateLocationBindings();
    }

    internal void UpdateLocationBindings()
    {
        foreach (var container in DecoratorContainers)
        {
            var item = ItemFromContainer(container);
            if (!ReferenceEquals(container, item))
                container.UpdateGeneratedLocationBinding(item, Editor?.DecoratorLocationMemberPath);
        }
    }

    internal void UpdateExtent(Rect bounds)
    {
        if (Editor is { } editor && ReferenceEquals(editor.DecoratorsHost, this) && editor.DecoratorsExtent != bounds)
            editor.DecoratorsExtent = bounds;
    }

    private DependencyObject? FocusedElement => XamlRoot is { } root ? FocusManager.GetFocusedElement(root) as DependencyObject : null;

    internal DecoratorContainer? FindContainer(DependencyObject? element)
    {
        for (; element != null && !ReferenceEquals(element, this); element = VisualTreeHelper.GetParent(element))
        {
            if (element is DecoratorContainer container && ReferenceEquals(container.Owner, this) &&
                ReferenceEquals(container.XamlRoot, XamlRoot))
                return container;
        }
        return null;
    }

    /// <summary>Restores the last focused decorator or its child.</summary>
    public bool TryRestoreFocus()
    {
        if (FindContainer(FocusedElement) is not null)
            return true;
        return LastFocusedElement is { } control && FindContainer(control) is { } container && Focus(control, container);
    }

    /// <summary>Moves keyboard focus within this layer in the given direction.</summary>
    public bool TryMoveFocus(FocusNavigationDirection direction)
    {
        var focus = FocusedElement;
        var current = FindContainer(focus);
        return _directionHistory.TryMove(current, direction, () =>
        {
            if (current != null)
                return ReferenceEquals(current, focus) ? FindNextFocusTarget(current, direction) : current;
            return GraphFocusNavigation.FindNext(GetFocusableTargets(), null, Viewport, direction);
        }, target => target.Owner == this, target =>
        {
            _lastFocusedElement = new(target);
            OnElementFocused(target);
        });
    }

    protected virtual DecoratorContainer? FindNextFocusTarget(DecoratorContainer current, FocusNavigationDirection direction) =>
        GraphFocusNavigation.FindNext(GetFocusableTargets(), current, Viewport, direction);

    private Rect Viewport => Editor is { } editor ? new Rect(editor.ViewportLocation, editor.ViewportSize) : default;

    private DecoratorContainer[] GetFocusableTargets() => DecoratorContainers.Where(GraphFocusNavigation.CanFocus).ToArray();

    private bool Focus(Control target, DecoratorContainer container)
    {
        if (!GraphFocusNavigation.CanFocus(target) || !target.Focus(FocusState.Keyboard))
            return false;
        _lastFocusedElement = new(target);
        OnElementFocused(container);
        return true;
    }

    protected virtual void OnElementFocused(DecoratorContainer target)
    {
        if (NodifyEditor.AutoPanOnNodeFocus)
            Editor?.BringIntoView(target.Bounds, NodifyEditor.BringIntoViewEdgeOffset);
    }
}

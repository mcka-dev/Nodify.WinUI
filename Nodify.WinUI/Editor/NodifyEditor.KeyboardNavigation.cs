using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Nodify.Interactivity;
using Nodify.Automation;
using Windows.Foundation;
using Windows.System;

namespace Nodify;

public partial class NodifyEditor : IKeyboardNavigationLayer, IKeyboardNavigationLayerGroup
{
    public static bool AutoRegisterConnectionsLayer { get; set; } = true;
    public static bool PanViewportOnKeyboardDrag { get; set; } = true;
    public static double MinimumNavigationStepSize { get; set; } = 10d;

    private readonly List<IKeyboardNavigationLayer> _navigationLayers = new();
    private readonly GraphFocusHistory<ItemContainer> _nodeFocus = new();
    private ConnectionsMultiSelector? _autoConnectionsLayer;
    private DecoratorsControl? _autoDecoratorsLayer;
    private bool _restoringNavigationFocus;

    public IKeyboardNavigationLayer? ActiveNavigationLayer { get; private set; }
    public IKeyboardNavigationLayer KeyboardNavigationLayer => this;

    KeyboardNavigationLayerId IKeyboardNavigationLayer.Id => KeyboardNavigationLayerId.Nodes;
    IKeyboardFocusTarget<UIElement>? IKeyboardNavigationLayer.LastFocusedElement =>
        _nodeFocus.Last is { } node && node.SelectionOwner == this ? node : null;
    int IReadOnlyCollection<IKeyboardNavigationLayer>.Count => _navigationLayers.Count;

    public event Action<KeyboardNavigationLayerId>? ActiveNavigationLayerChanged;

    protected override AutomationPeer OnCreateAutomationPeer() => new NodifyEditorAutomationPeer(this);

    private void InitializeKeyboardNavigation()
    {
        RegisterNavigationLayer(this);
        ActiveNavigationLayer = this;
        GotFocus += OnGraphGotFocus;
        LosingFocus += OnGraphLosingFocus;
        PreviewKeyDown += OnNavigationPreviewKeyDown;
    }

    public bool RegisterNavigationLayer(IKeyboardNavigationLayer layer)
    {
        ArgumentNullException.ThrowIfNull(layer);
        if (FindLayer(layer.Id) != null)
            return false;
        _navigationLayers.Add(layer);
        return true;
    }

    public bool RemoveNavigationLayer(KeyboardNavigationLayerId layerId)
    {
        var layer = FindLayer(layerId);
        if (layer == null)
            return false;
        int index = _navigationLayers.IndexOf(layer);
        _navigationLayers.RemoveAt(index);
        if (ReferenceEquals(ActiveNavigationLayer, layer))
        {
            if (_navigationLayers.Count == 0)
            {
                ActiveNavigationLayer = null;
                layer.OnDeactivated();
            }
            else
                ActivateLayer(_navigationLayers[(index - 1 + _navigationLayers.Count) % _navigationLayers.Count], moveFocus: true);
        }
        return true;
    }

    public bool ActivateNavigationLayer(KeyboardNavigationLayerId layerId)
    {
        RefreshNavigationHosts();
        return FindLayer(layerId) is { } layer && ActivateLayer(layer, moveFocus: true);
    }

    public bool ActivateNextNavigationLayer() => CycleNavigationLayer(1);
    public bool ActivatePreviousNavigationLayer() => CycleNavigationLayer(-1);
    public bool MoveFocus(FocusNavigationDirection direction) => ActiveNavigationLayer?.TryMoveFocus(direction) == true;

    public IEnumerator<IKeyboardNavigationLayer> GetEnumerator() => _navigationLayers.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    bool IKeyboardNavigationLayer.TryMoveFocus(FocusNavigationDirection direction)
    {
        var focus = CurrentGraphFocus;
        var current = FindNode(focus);
        return _nodeFocus.TryMove(current, direction, () =>
        {
            if (current != null)
                return ReferenceEquals(current, focus) ? FindNextFocusTarget(current, direction) : current;
            return GraphFocusNavigation.FindNext(GetFocusableNodes(), null, new Rect(ViewportLocation, ViewportSize), direction);
        }, OwnsNode, OnElementFocused);
    }

    bool IKeyboardNavigationLayer.TryRestoreFocus() => _nodeFocus.TryRestore(OwnsNode, OnElementFocused);
    void IKeyboardNavigationLayer.OnActivated() { }
    void IKeyboardNavigationLayer.OnDeactivated() { }

    protected virtual ItemContainer? FindNextFocusTarget(ItemContainer currentContainer, FocusNavigationDirection direction) =>
        GraphFocusNavigation.FindNext(GetFocusableNodes(), currentContainer, new Rect(ViewportLocation, ViewportSize), direction);

    protected virtual void OnElementFocused(IKeyboardFocusTarget<ItemContainer> target)
    {
        if (AutoPanOnNodeFocus)
            BringIntoView(target.Bounds, BringIntoViewEdgeOffset);
    }

    protected virtual void OnKeyboardNavigationLayerActivated(IKeyboardNavigationLayer layer)
    {
        var parent = FindEditor(VisualTreeHelper.GetParent(this));
        if (parent != null && !parent.ContainsGraphElement(CurrentGraphFocus))
            return;
        RestoreOrEnterLayer(layer);
    }

    protected internal virtual bool IsNavigationTrigger(DependencyObject? element) =>
        element is NodifyEditor or ItemContainer or ConnectionContainer or DecoratorContainer;

    internal Control? CurrentGraphFocus => XamlRoot is { } root ? FocusManager.GetFocusedElement(root) as Control : null;

    internal bool ContainsGraphElement(DependencyObject? visual)
    {
        for (var current = visual; current != null; current = VisualTreeHelper.GetParent(current))
            if (ReferenceEquals(this, current))
                return true;
        return false;
    }

    internal Control? FindNavigationTrigger(DependencyObject? element)
    {
        for (var current = element; current != null; current = VisualTreeHelper.GetParent(current))
            if (IsNavigationTrigger(current))
                return ReferenceEquals(FindEditor(current), this) ? current as Control : null;
        return null;
    }

    private ItemContainer? FindNode(DependencyObject? element) =>
        FindNavigationTrigger(element) is ItemContainer item && OwnsNode(item) ? item : null;

    private bool OwnsNode(ItemContainer item) => item.SelectionOwner == this;

    private ItemContainer[] GetFocusableNodes() => Items.Select(ContainerFromItem).OfType<ItemContainer>()
        .Where(GraphFocusNavigation.CanFocus).ToArray();

    private IKeyboardNavigationLayer? FindLayer(KeyboardNavigationLayerId id) => _navigationLayers.Find(layer => layer.Id == id);

    private void RefreshNavigationHosts()
    {
        UpdateAutoLayer(ref _autoConnectionsLayer, AutoRegisterConnectionsLayer ? ConnectionsHost : null);
        UpdateAutoLayer(ref _autoDecoratorsLayer, AutoRegisterDecoratorsLayer ? DecoratorsHost : null);
    }

    private void UpdateAutoLayer<T>(ref T? registered, T? replacement) where T : class, IKeyboardNavigationLayer
    {
        if (ReferenceEquals(registered, replacement))
            return;
        if (registered != null && ReferenceEquals(FindLayer(registered.Id), registered))
            RemoveNavigationLayer(registered.Id);
        registered = replacement != null && RegisterNavigationLayer(replacement) ? replacement : null;
    }

    private bool CycleNavigationLayer(int increment)
    {
        RefreshNavigationHosts();
        int count = _navigationLayers.Count;
        if (count == 0)
            return false;
        int current = ActiveNavigationLayer == null ? -1 : _navigationLayers.IndexOf(ActiveNavigationLayer);
        if (current < 0 && increment < 0)
            current = 0;
        for (int step = 1; step <= count; step++)
        {
            var candidate = _navigationLayers[(current + step * increment + count) % count];
            // An empty built-in layer remains available to explicit callers but can't take keyboard focus.
            if (ReferenceEquals(candidate, this) && !GetFocusableNodes().Any() && count > 1 ||
                candidate is ConnectionsMultiSelector links && !links.HasNavigationTarget ||
                candidate is DecoratorsControl decorators && !decorators.HasNavigationTarget)
                continue;
            return ActivateLayer(candidate, moveFocus: true);
        }
        return false;
    }

    private bool ActivateLayer(IKeyboardNavigationLayer layer, bool moveFocus)
    {
        var previous = ActiveNavigationLayer;
        ActiveNavigationLayer = layer;
        if (moveFocus || !ReferenceEquals(previous, layer))
        {
            previous?.OnDeactivated();
            layer.OnActivated();
        }
        if (moveFocus)
            OnKeyboardNavigationLayerActivated(layer);
        if (moveFocus || !ReferenceEquals(previous, layer))
            ActiveNavigationLayerChanged?.Invoke(layer.Id);
        return true;
    }

    private void RestoreOrEnterLayer(IKeyboardNavigationLayer layer)
    {
        if (_restoringNavigationFocus)
            return;
        _restoringNavigationFocus = true;
        try
        {
            if (!layer.TryRestoreFocus() && AutoFocusFirstElement)
                layer.TryMoveFocus(FocusNavigationDirection.Next);
        }
        finally
        {
            _restoringNavigationFocus = false;
        }
    }

    private void OnGraphGotFocus(object sender, RoutedEventArgs args) => SetLayerFromCurrentFocus();

    private void SetLayerFromCurrentFocus()
    {
        if (_restoringNavigationFocus || CurrentGraphFocus is not { } focus || !ReferenceEquals(FindEditor(focus), this))
            return;

        if (ReferenceEquals(this, focus))
        {
            if (FocusState == FocusState.Keyboard && ActiveNavigationLayer is { } active)
                RestoreOrEnterLayer(active);
            return;
        }

        if (FindNode(focus) is { } node)
        {
            _nodeFocus.Remember(node);
            if (ReferenceEquals(FindLayer(KeyboardNavigationLayerId.Nodes), this))
                ActivateLayer(this, moveFocus: false);
        }
        else if (ConnectionsHost?.GetNavigationContainer(focus) is { } link)
        {
            ConnectionsHost.RememberNavigationContainer(link);
            if (FindLayer(KeyboardNavigationLayerId.Connections) is { } links)
                ActivateLayer(links, moveFocus: false);
        }
        else if (DecoratorsHost?.FindContainer(focus) != null && FindLayer(KeyboardNavigationLayerId.Decorators) is { } decorators)
            ActivateLayer(decorators, moveFocus: false);
    }

    private void OnGraphLosingFocus(UIElement sender, LosingFocusEventArgs args)
    {
        if (args.Handled || args.InputDevice != FocusInputDeviceKind.Keyboard ||
            args.OldFocusedElement is not { } source || IsNavigationTrigger(source) ||
            args.NewFocusedElement == null || ContainsGraphElement(args.NewFocusedElement))
            return;
        if (FindNavigationTrigger(source) is { } container && GraphFocusNavigation.CanFocus(container))
            args.Handled = args.TrySetNewFocusedElement(container);
    }

    private void OnNavigationPreviewKeyDown(object sender, KeyRoutedEventArgs args)
    {
        // Text input and tab navigation can consume this chord before the bubbling route reaches the editor.
        if (args.Handled || args.OriginalKey != VirtualKey.Tab ||
            (KeyboardState.Modifiers & VirtualKeyModifiers.Control) == 0 ||
            args.OriginalSource is not DependencyObject source ||
            FindNavigationTrigger(source) is not { } container || ReferenceEquals(source, container))
            return;

        args.Handled = container.Focus(FocusState.Keyboard);
    }

    private static NodifyEditor? FindEditor(DependencyObject? visual)
    {
        for (var parent = visual; parent != null; parent = VisualTreeHelper.GetParent(parent))
            if (parent is NodifyEditor editor)
                return editor;
        return null;
    }

    internal double NavigationStep
    {
        get
        {
            double cell = GridCellSize;
            return cell >= MinimumNavigationStepSize ? cell : Math.Ceiling(MinimumNavigationStepSize / cell) * cell / ViewportZoom;
        }
    }
}

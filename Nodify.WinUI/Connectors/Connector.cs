using System.Collections.Generic;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Nodify.Events;
using Nodify.Interactivity;
using Windows.Foundation;

namespace Nodify;

/// <summary>Exposes the point in graph coordinates to which connections attach.</summary>
[TemplatePart(Name = ElementConnector, Type = typeof(FrameworkElement))]
public partial class Connector : Control
{
    protected const string ElementConnector = "PART_Connector";

    public static readonly DependencyProperty AnchorProperty = DependencyProperty.Register(
        nameof(Anchor), typeof(Point), typeof(Connector), new PropertyMetadata(default(Point)));
    public static readonly DependencyProperty IsConnectedProperty = DependencyProperty.Register(
        nameof(IsConnected), typeof(bool), typeof(Connector), new PropertyMetadata(false, OnIsConnectedChanged));
    public static readonly DependencyProperty HasCustomContextMenuProperty = DependencyProperty.Register(
        nameof(HasCustomContextMenu), typeof(bool), typeof(Connector), new PropertyMetadata(false));

    /// <summary>The minimum item selection count that enables offscreen anchor optimization.</summary>
    public static uint OptimizeMinimumSelectedItems = 100;

    /// <summary>The margin around the viewport within which anchors continue to update, in screen DIPs.</summary>
    public static double OptimizeSafeZone = 1000d;

    /// <summary>Enables the selection and viewport checks before automatic anchor updates.</summary>
    public static bool EnableOptimizations;

    private FrameworkElement? _thumb;
    private List<(UIElement Element, long Left, long Top)>? _canvasOffsets;
    private Point? _anchorOffset;
    private Point _lastUpdatedContainerPosition;
    private bool _anchorUpdateDeferred;
    private bool _canvasUpdateQueued;

    public Connector()
    {
        DefaultStyleKey = typeof(Connector);
        InputProcessor.AddSharedHandlers(this);
        InputProcessor.Attach(this);
        Loaded += OnConnectorLoaded;
        Unloaded += OnConnectorUnloaded;
    }

    public Point Anchor
    {
        get => (Point)GetValue(AnchorProperty);
        set => SetValue(AnchorProperty, value);
    }

    public bool IsConnected
    {
        get => (bool)GetValue(IsConnectedProperty);
        set => SetValue(IsConnectedProperty, value);
    }

    public bool HasCustomContextMenu
    {
        get => (bool)GetValue(HasCustomContextMenuProperty);
        set => SetValue(HasCustomContextMenuProperty, value);
    }

    public bool HasContextMenu => ContextFlyout != null || HasCustomContextMenu;
    public ItemContainer? Container { get; private set; }
    public NodifyEditor? Editor { get; private set; }
    public EditorGestures ActualGestures => Editor?.ActualGestures ?? EditorGestures.Mappings;
    protected internal FrameworkElement Thumb => _thumb ?? this;
    protected InputProcessor InputProcessor { get; } = new();

    protected override void OnApplyTemplate()
    {
        UntrackCanvasOffsets();
        base.OnApplyTemplate();
        _thumb = GetTemplateChild(ElementConnector) as FrameworkElement;
        _anchorOffset = null;
        if (IsConnected && Container != null)
            TrackCanvasOffsets();
        UpdateConnectedVisualState();
        PendingConnection.RefreshTargetVisual(this);
    }

    /// <summary>Updates the anchor using the container's committed location.</summary>
    public void UpdateAnchor()
    {
        if (Container is { } container)
            UpdateAnchor(container.Location);
    }

    /// <summary>Updates the anchor using the supplied graph origin.</summary>
    protected void UpdateAnchor(Point location)
    {
        var thumb = Thumb;
        // A layout update can arrive while a control is leaving the visual tree, before Unloaded.
        if (Container is not { } container || !HasVisualAncestor(thumb, container))
            return;

        var size = thumb.RenderSize;
        // DesiredSize includes the margin; preserve the centering used by the WPF connector.
        var center = new Point((size.Width - container.RenderSize.Width + container.DesiredSize.Width) / 2,
            (size.Height - container.RenderSize.Height + container.DesiredSize.Height) / 2);
        var offset = thumb.TransformToVisual(container).TransformPoint(center);
        _anchorOffset = offset;
        PublishAnchor(location, offset);
    }

    private void PublishAnchor(Point location, Point offset)
    {
        var anchor = new Point(location.X + offset.X, location.Y + offset.Y);
        _lastUpdatedContainerPosition = location;
        _anchorUpdateDeferred = false;
        if (Anchor != anchor)
            Anchor = anchor;
    }

    /// <summary>Updates a connected anchor when the selection and viewport checks allow it.</summary>
    protected void UpdateAnchorOptimized(Point location)
    {
        if (CanUpdateAnchor(location))
            UpdateAnchor(location);
    }

    private bool CanUpdateAnchor(Point location)
    {
        if (!IsConnected || !IsLoaded || Editor is not { } editor)
            return false;

        if (EnableOptimizations && editor.SelectedContainersCount >= OptimizeMinimumSelectedItems)
        {
            var origin = editor.ViewportLocation;
            var size = editor.ViewportSize;
            double offset = OptimizeSafeZone / editor.ViewportZoom;
            if (location.X < origin.X - offset || location.X > origin.X + size.Width + offset ||
                location.Y < origin.Y - offset || location.Y > origin.Y + size.Height + offset)
            {
                _anchorUpdateDeferred = true;
                return false;
            }
        }

        return true;
    }

    /// <summary>Allows a connector template to exclude its interactive content from pointer gestures.</summary>
    protected virtual bool IsPointerGestureSource(object originalSource) => true;

    internal void ProcessInputEvent(InputEventArgs e)
    {
        if (e.Kind is InputEventKind.PointerPressed or InputEventKind.PointerReleased && !IsPointerGestureSource(e.OriginalSource))
            return;

        if (e.Kind == InputEventKind.KeyUp && e.KeyArgs is { } key &&
            Editor?.PendingConnectionOverlay?.TryCompleteWithHotKey(key.OriginalKey) == true)
        {
            e.Handled = true;
            return;
        }

        Editor?.UpdateInputLocation(e);
        InputProcessor.ProcessRoutedEvent(this, e);
    }

    private static void OnIsConnectedChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var connector = (Connector)sender;
        bool connected = (bool)args.NewValue;
        connector.UpdateConnectedVisualState();
        if (connector.Container != null)
        {
            if (connected)
                connector.TrackLayout();
            else
                connector.UntrackLayout();
        }
        if (connected)
            connector.UpdateAnchor();
    }

    private void OnConnectorLoaded(object sender, RoutedEventArgs args)
    {
        AttachToContainer();
        UpdateConnectedVisualState();
    }

    private void OnConnectorUnloaded(object sender, RoutedEventArgs args)
    {
        AbortConnecting();
        DetachFromContainer();
        InputProcessor.ResetHandlers();
    }

    private void AttachToContainer()
    {
        ItemContainer? container = null;
        NodifyEditor? editor = null;
        for (var parent = VisualTreeHelper.GetParent(this); parent != null; parent = VisualTreeHelper.GetParent(parent))
        {
            if (parent is NodifyEditor owner)
            {
                editor = owner;
                break;
            }
            if (container == null && parent is ItemContainer item)
                container = item;
        }

        if (Container != container || Editor != editor)
        {
            DetachFromContainer();
            Container = container;
            Editor = editor;

            if (container != null)
            {
                container.PreviewLocationChanged += OnPreviewLocationChanged;
                ItemContainer.AddLocationChangedHandler(container, OnContainerLocationChanged, handledEventsToo: true);
                if (IsConnected)
                    TrackLayout();
            }
            if (editor != null)
                NodifyEditor.AddViewportUpdatedHandler(editor, OnViewportUpdated, handledEventsToo: true);
        }

        if (container != null)
            UpdateAnchorOptimized(container.PreviewLocation);
    }

    private void DetachFromContainer()
    {
        if (IsPendingConnection)
            ResetConnecting(Editor);

        if (Container is { } container)
        {
            container.PreviewLocationChanged -= OnPreviewLocationChanged;
            ItemContainer.RemoveLocationChangedHandler(container, OnContainerLocationChanged);
            UntrackLayout();
        }
        if (Editor is { } editor)
            NodifyEditor.RemoveViewportUpdatedHandler(editor, OnViewportUpdated);
        Container = null;
        Editor = null;
        _anchorOffset = null;
        _anchorUpdateDeferred = false;
    }

    private void TrackLayout()
    {
        LayoutUpdated += OnLayoutUpdated;
        TrackCanvasOffsets();
    }

    private void UntrackLayout()
    {
        LayoutUpdated -= OnLayoutUpdated;
        UntrackCanvasOffsets();
    }

    private void TrackCanvasOffsets()
    {
        // Canvas can update the visual offset without invalidating layout.
        for (UIElement? element = Thumb; element != null && !ReferenceEquals(element, Container);)
        {
            var parent = VisualTreeHelper.GetParent(element) as UIElement;
            if (parent is Canvas)
            {
                long left = element.RegisterPropertyChangedCallback(Canvas.LeftProperty, OnCanvasOffsetChanged);
                long top = element.RegisterPropertyChangedCallback(Canvas.TopProperty, OnCanvasOffsetChanged);
                (_canvasOffsets ??= new()).Add((element, left, top));
            }
            element = parent;
        }
    }

    private void UntrackCanvasOffsets()
    {
        if (_canvasOffsets == null)
            return;

        foreach (var (element, left, top) in _canvasOffsets)
        {
            element.UnregisterPropertyChangedCallback(Canvas.LeftProperty, left);
            element.UnregisterPropertyChangedCallback(Canvas.TopProperty, top);
        }
        _canvasOffsets.Clear();
    }

    private void OnCanvasOffsetChanged(DependencyObject sender, DependencyProperty property)
    {
        _anchorOffset = null;
        if (!_canvasUpdateQueued)
            _canvasUpdateQueued = DispatcherQueue.TryEnqueue(RefreshCanvasOffset);
    }

    private void RefreshCanvasOffset()
    {
        _canvasUpdateQueued = false;
        if (Container is { } container)
            UpdateAnchorOptimized(container.PreviewLocation);
    }

    private void OnLayoutUpdated(object? sender, object args)
    {
        // The template part can move after a sibling is arranged without changing either element's size.
        if (Container is { } container)
            UpdateAnchorOptimized(container.PreviewLocation);
    }

    private void OnPreviewLocationChanged(Point location)
    {
        if (!CanUpdateAnchor(location))
            return;

        // Drag preview translates the whole item through Composition without arranging its content.
        if (_anchorOffset is { } offset && !_anchorUpdateDeferred)
            PublishAnchor(location, offset);
        else
            UpdateAnchor(location);
    }

    private void OnContainerLocationChanged(object? sender, LocationChangedEventArgs args)
    {
        if (ReferenceEquals(args.Source, Container))
            UpdateAnchorOptimized(args.NewLocation);
    }

    private void OnViewportUpdated(object? sender, ViewportUpdatedEventArgs args)
    {
        if (ReferenceEquals(args.OriginalSource, Editor) && Container is { } container &&
            container.PreviewLocation == container.Location && (_anchorUpdateDeferred || _lastUpdatedContainerPosition != container.Location))
            UpdateAnchorOptimized(container.Location);
    }

    private static bool HasVisualAncestor(DependencyObject element, DependencyObject ancestor)
    {
        for (var parent = VisualTreeHelper.GetParent(element); parent != null; parent = VisualTreeHelper.GetParent(parent))
            if (ReferenceEquals(parent, ancestor))
                return true;
        return false;
    }

    private void UpdateConnectedVisualState() =>
        VisualStateManager.GoToState(this, IsConnected ? "Connected" : "Disconnected", false);
}

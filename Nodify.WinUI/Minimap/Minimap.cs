using System;
using System.Numerics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Nodify.Events;
using Nodify.Interactivity;
using Windows.Foundation;

namespace Nodify;

/// <summary>Shows a scaled graph and requests changes to its editor viewport.</summary>
[StyleTypedProperty(Property = nameof(ViewportStyle), StyleTargetType = typeof(Rectangle))]
[StyleTypedProperty(Property = nameof(ItemContainerStyle), StyleTargetType = typeof(MinimapItem))]
[TemplatePart(Name = ElementItemsHost, Type = typeof(FrameworkElement))]
[TemplatePart(Name = ElementViewport, Type = typeof(Rectangle))]
public partial class Minimap : ItemsControl
{
    protected const string ElementItemsHost = "PART_ItemsHost";
    protected const string ElementViewport = "PART_Viewport";
    private const double WheelDelta = 120d;

    public static readonly DependencyProperty ViewportLocationProperty = DependencyProperty.Register(
        nameof(ViewportLocation), typeof(Point), typeof(Minimap), new PropertyMetadata(default(Point), OnViewportLocationChanged));
    public static readonly DependencyProperty ViewportSizeProperty = DependencyProperty.Register(
        nameof(ViewportSize), typeof(Size), typeof(Minimap), new PropertyMetadata(default(Size), OnViewportLayoutChanged));
    public static readonly DependencyProperty ViewportStyleProperty = DependencyProperty.Register(
        nameof(ViewportStyle), typeof(Style), typeof(Minimap), new PropertyMetadata(null));
    public static readonly DependencyProperty ExtentProperty = DependencyProperty.Register(
        nameof(Extent), typeof(Rect), typeof(Minimap), new PropertyMetadata(default(Rect), OnExtentChanged));
    public static readonly DependencyProperty ItemsExtentProperty = DependencyProperty.Register(
        nameof(ItemsExtent), typeof(Rect), typeof(Minimap), new PropertyMetadata(default(Rect)));
    public static readonly DependencyProperty MaxViewportOffsetProperty = DependencyProperty.Register(
        nameof(MaxViewportOffset), typeof(Size), typeof(Minimap), new PropertyMetadata(new Size(2000, 2000)));
    public static readonly DependencyProperty ResizeToViewportProperty = DependencyProperty.Register(
        nameof(ResizeToViewport), typeof(bool), typeof(Minimap), new PropertyMetadata(false, OnViewportLayoutChanged));
    public static readonly DependencyProperty IsReadOnlyProperty = DependencyProperty.Register(
        nameof(IsReadOnly), typeof(bool), typeof(Minimap), new PropertyMetadata(false));
    public static readonly DependencyProperty InputGesturesProperty = DependencyProperty.Register(
        nameof(InputGestures), typeof(EditorGestures.MinimapGestures), typeof(Minimap), new PropertyMetadata(null));
    public static readonly DependencyProperty ItemLocationMemberPathProperty = DependencyProperty.Register(
        nameof(ItemLocationMemberPath), typeof(string), typeof(Minimap), new PropertyMetadata(null, OnItemLocationMemberPathChanged));

    private readonly RectangleGeometry _clip = new();
    private FrameworkElement? _itemsHostPart;
    private Rectangle? _viewportRect;
    private Point _initialViewportLocation;

    public Minimap()
    {
        DefaultStyleKey = typeof(Minimap);
        InputProcessor.AddSharedHandlers(this);
        InputProcessor.Attach(this);
        Unloaded += (_, _) => InputProcessor.ResetHandlers();
        SizeChanged += (_, args) => _clip.Rect = new Rect(default, args.NewSize);
    }

    public Point ViewportLocation
    {
        get => (Point)GetValue(ViewportLocationProperty);
        set
        {
            if (!ViewportLocation.Equals(value))
                SetValue(ViewportLocationProperty, value);
        }
    }

    public Size ViewportSize
    {
        get => (Size)GetValue(ViewportSizeProperty);
        set => SetValue(ViewportSizeProperty, value);
    }

    public Style? ViewportStyle
    {
        get => (Style?)GetValue(ViewportStyleProperty);
        set => SetValue(ViewportStyleProperty, value);
    }

    public Rect Extent
    {
        get => (Rect)GetValue(ExtentProperty);
        set => SetValue(ExtentProperty, value);
    }

    public Rect ItemsExtent
    {
        get => (Rect)GetValue(ItemsExtentProperty);
        set => SetValue(ItemsExtentProperty, value);
    }

    public Size MaxViewportOffset
    {
        get => (Size)GetValue(MaxViewportOffsetProperty);
        set => SetValue(MaxViewportOffsetProperty, value);
    }

    public bool ResizeToViewport
    {
        get => (bool)GetValue(ResizeToViewportProperty);
        set => SetValue(ResizeToViewportProperty, value);
    }

    public bool IsReadOnly
    {
        get => (bool)GetValue(IsReadOnlyProperty);
        set => SetValue(IsReadOnlyProperty, value);
    }

    public EditorGestures.MinimapGestures? InputGestures
    {
        get => (EditorGestures.MinimapGestures?)GetValue(InputGesturesProperty);
        set => SetValue(InputGesturesProperty, value);
    }

    /// <summary>Gets or sets the graph location property bound on generated item containers.</summary>
    public string? ItemLocationMemberPath
    {
        get => (string?)GetValue(ItemLocationMemberPathProperty);
        set => SetValue(ItemLocationMemberPathProperty, value);
    }

    public event ZoomEventHandler Zoom
    {
        add => AddZoomHandler(this, value);
        remove => RemoveZoomHandler(this, value);
    }

    public static void AddZoomHandler(UIElement target, ZoomEventHandler handler, bool handledEventsToo = false) =>
        EditorEventRoute<ZoomEventArgs>.Add(target, handler.Invoke, handledEventsToo);

    public static void RemoveZoomHandler(UIElement target, ZoomEventHandler handler) =>
        EditorEventRoute<ZoomEventArgs>.Remove(target, handler.Invoke);

    public static bool AllowPanningCancellation { get; set; } = true;
    public static double NavigationStepSize { get; set; } = 50d;
    public EditorGestures.MinimapGestures ActualGestures => InputGestures ?? EditorGestures.Mappings.Minimap;
    public Point MouseLocation { get; private set; }
    protected Panel? ItemsHost => _itemsHostPart as Panel ?? ItemsPanelRoot;
    protected bool IsPanning { get; private set; }
    protected InputProcessor InputProcessor { get; } = new();

    protected override void OnApplyTemplate()
    {
        InputProcessor.ResetHandlers();
        base.OnApplyTemplate();

        _itemsHostPart = (GetTemplateChild(ElementItemsHost) ?? (FrameworkElement?)ItemsPanelRoot ?? FindItemsPresenter(this)) switch
        {
            Panel panel => panel,
            ItemsPresenter presenter => presenter,
            _ => throw new InvalidOperationException($"{ElementItemsHost} is missing or is not a Panel or ItemsPresenter.")
        };
        _viewportRect = GetTemplateChild(ElementViewport) as Rectangle;
        Clip ??= _clip;
        RefreshViewport();
    }

    private static ItemsPresenter? FindItemsPresenter(DependencyObject root)
    {
        int count = VisualTreeHelper.GetChildrenCount(root);
        for (int i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is ItemsPresenter presenter)
                return presenter;
            if (child is not ItemsControl && FindItemsPresenter(child) is { } nested)
                return nested;
        }
        return null;
    }

    protected override DependencyObject GetContainerForItemOverride() => new MinimapItem();

    protected override bool IsItemItsOwnContainerOverride(object item) => item is MinimapItem;

    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        if (element is MinimapItem container && !ReferenceEquals(container, item))
            container.UpdateGeneratedLocationBinding(item, ItemLocationMemberPath);
    }

    protected override void ClearContainerForItemOverride(DependencyObject element, object item)
    {
        if (element is MinimapItem container && !ReferenceEquals(container, item))
            container.UpdateGeneratedLocationBinding(null, null);
        base.ClearContainerForItemOverride(element, item);
    }

    private static void OnItemLocationMemberPathChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var minimap = (Minimap)sender;
        for (int i = 0; i < minimap.Items.Count; i++)
        {
            var item = minimap.Items[i];
            if (minimap.ContainerFromIndex(i) is MinimapItem container && !ReferenceEquals(item, container))
                container.UpdateGeneratedLocationBinding(item, (string?)args.NewValue);
        }
    }

    internal void ApplyMeasuredExtents(MinimapPanel panel, Rect extent, Rect itemsExtent)
    {
        if (!ReferenceEquals(panel, ItemsHost))
            return;
        if (ItemsExtent != itemsExtent)
            ItemsExtent = itemsExtent;
        if (Extent != extent)
            Extent = extent;
    }

    private static void OnViewportLocationChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var minimap = (Minimap)sender;
        if (minimap.ResizeToViewport)
            minimap.ItemsHost?.InvalidateMeasure();
        minimap.RefreshViewport();
    }

    private static void OnViewportLayoutChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var minimap = (Minimap)sender;
        minimap.ItemsHost?.InvalidateMeasure();
        minimap.RefreshViewport();
    }

    private static void OnExtentChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args) =>
        ((Minimap)sender).RefreshViewport();

    private void RefreshViewport()
    {
        if (_viewportRect == null)
            return;

        var size = ViewportSize;
        var location = ViewportLocation;
        var extent = Extent;
        _viewportRect.Width = size.Width;
        _viewportRect.Height = size.Height;
        Canvas.SetLeft(_viewportRect, location.X - extent.X);
        Canvas.SetTop(_viewportRect, location.Y - extent.Y);
    }

    internal void ProcessInputEvent(InputEventArgs e)
    {
        if (e.PointerArgs is { } pointer)
            TrackPointer(pointer);
        InputProcessor.ProcessRoutedEvent(this, e);
    }

    internal void TrackPointer(PointerRoutedEventArgs args) => MouseLocation = GetLocationInsideMinimap(args);

    public Point GetLocationInsideMinimap(PointerRoutedEventArgs args) =>
        args.GetCurrentPoint(ItemsHost ?? (UIElement?)_itemsHostPart ?? this).Position;

    public Point GetLocationInsideMinimap(Point location, UIElement relativeTo) =>
        relativeTo.TransformToVisual(ItemsHost ?? (UIElement?)_itemsHostPart ?? this).TransformPoint(location);

    public void BeginPanning() => BeginPanning(MouseLocation);

    public void BeginPanning(Point location)
    {
        if (IsPanning || IsReadOnly)
            return;
        IsPanning = true;
        _initialViewportLocation = location;
        SetViewportLocation(location);
    }

    public void UpdatePanning(Point location) => SetViewportLocation(location);

    public void UpdatePanning(Vector2 amount)
    {
        if (!IsReadOnly)
            ViewportLocation = new Point(ViewportLocation.X - amount.X, ViewportLocation.Y - amount.Y);
    }

    public void EndPanning()
    {
        if (IsPanning)
            IsPanning = false;
    }

    public void CancelPanning()
    {
        if (IsPanning && AllowPanningCancellation)
            SetViewportLocation(_initialViewportLocation);
        EndPanning();
    }

    protected void SetViewportLocation(Point location)
    {
        var extent = Extent;
        var viewport = ViewportSize;
        double halfWidth = viewport.Width / 2;
        double halfHeight = viewport.Height / 2;
        double x = location.X - halfWidth + extent.X;
        double y = location.Y - halfHeight + extent.Y;

        var limit = MaxViewportOffset;
        if (limit.Width != 0 || limit.Height != 0)
        {
            var items = ItemsExtent;
            double right = ResizeToViewport ? items.Right : Math.Max(items.Right, items.Left + viewport.Width);
            double bottom = ResizeToViewport ? items.Bottom : Math.Max(items.Bottom, items.Top + viewport.Height);
            x = Math.Clamp(x, items.Left - halfWidth - limit.Width, right - halfWidth + limit.Width);
            y = Math.Clamp(y, items.Top - halfHeight - limit.Height, bottom - halfHeight + limit.Height);
        }
        ViewportLocation = new Point(x, y);
    }

    public void ZoomAtPosition(double zoom, Point location)
    {
        if (IsReadOnly)
            return;
        if (!ResizeToViewport)
            SetViewportLocation(location);
        SetZoom(zoom);
    }

    public void ZoomIn() => SetZoom(WheelZoom(WheelDelta));

    public void ZoomOut() => SetZoom(WheelZoom(-WheelDelta));

    public void ResetViewport()
    {
        ViewportLocation = default;
        SetZoom(1d);
    }

    internal static double WheelZoom(double delta) => Math.Pow(2d, delta / 3d / WheelDelta);

    private void SetZoom(double zoom)
    {
        var center = new Point(ViewportLocation.X + ViewportSize.Width / 2, ViewportLocation.Y + ViewportSize.Height / 2);
        EditorEventRoute<ZoomEventArgs>.Raise(this, new(zoom, center) { OriginalSource = this });
    }
}

using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Nodify.Events;
using Windows.Foundation;

namespace Nodify;

public partial class NodifyEditor
{
    private const double DefaultMinViewportZoom = 0.1d;

    public static readonly DependencyProperty ViewportLocationProperty = DependencyProperty.Register(
        nameof(ViewportLocation), typeof(Point), typeof(NodifyEditor), new PropertyMetadata(default(Point), OnViewportLocationChanged));

    public Point ViewportLocation
    {
        get => (Point)GetValue(ViewportLocationProperty);
        set
        {
            // Compiled TwoWay bindings can echo the value as a new WinRT box.
            if (!ViewportLocation.Equals(value))
                SetValue(ViewportLocationProperty, value);
        }
    }

    public static readonly DependencyProperty ViewportSizeProperty = DependencyProperty.Register(
        nameof(ViewportSize), typeof(Size), typeof(NodifyEditor), new PropertyMetadata(default(Size), OnViewportSizeChanged));

    public Size ViewportSize
    {
        get => (Size)GetValue(ViewportSizeProperty);
        set => SetValue(ViewportSizeProperty, value);
    }

    public static readonly DependencyProperty ItemsExtentProperty = DependencyProperty.Register(
        nameof(ItemsExtent), typeof(Rect), typeof(NodifyEditor), new PropertyMetadata(default(Rect), OnExtentChanged));

    public Rect ItemsExtent
    {
        get => (Rect)GetValue(ItemsExtentProperty);
        set => SetValue(ItemsExtentProperty, value);
    }

    public static readonly DependencyProperty ViewportZoomProperty = DependencyProperty.Register(
        nameof(ViewportZoom), typeof(double), typeof(NodifyEditor), new PropertyMetadata(1d, OnZoomValueChanged));

    public double ViewportZoom
    {
        get => (double)GetValue(ViewportZoomProperty);
        set => SetRequestedZoom(ViewportZoomProperty, value);
    }

    public static readonly DependencyProperty MinViewportZoomProperty = DependencyProperty.Register(
        nameof(MinViewportZoom), typeof(double), typeof(NodifyEditor), new PropertyMetadata(DefaultMinViewportZoom, OnZoomValueChanged));

    public double MinViewportZoom
    {
        get => (double)GetValue(MinViewportZoomProperty);
        set => SetRequestedZoom(MinViewportZoomProperty, value);
    }

    /// <summary>
    /// Gets the lowest supported value of <see cref="MinViewportZoom"/> for this editor type.
    /// </summary>
    /// <remarks>
    /// Override with a fixed, finite, positive value to allow a lower limit.
    /// Set <see cref="MinViewportZoom"/> to opt in to that value.
    /// </remarks>
    protected virtual double ViewportZoomLowerBound => DefaultMinViewportZoom;

    public static readonly DependencyProperty MaxViewportZoomProperty = DependencyProperty.Register(
        nameof(MaxViewportZoom), typeof(double), typeof(NodifyEditor), new PropertyMetadata(2d, OnZoomValueChanged));

    public double MaxViewportZoom
    {
        get => (double)GetValue(MaxViewportZoomProperty);
        set => SetRequestedZoom(MaxViewportZoomProperty, value);
    }

    public static readonly DependencyProperty ViewportTransformProperty = DependencyProperty.Register(
        nameof(ViewportTransform), typeof(Transform), typeof(NodifyEditor), new PropertyMetadata(null));

    public Transform ViewportTransform
    {
        get => (Transform)GetValue(ViewportTransformProperty);
        private set => SetValue(ViewportTransformProperty, value);
    }

    public static readonly DependencyProperty MouseLocationProperty = DependencyProperty.Register(
        nameof(MouseLocation), typeof(Point), typeof(NodifyEditor), new PropertyMetadata(default(Point)));

    public Point MouseLocation
    {
        get => (Point)GetValue(MouseLocationProperty);
        protected set => SetValue(MouseLocationProperty, value);
    }

    public static readonly DependencyProperty DisableZoomingProperty = DependencyProperty.Register(
        nameof(DisableZooming), typeof(bool), typeof(NodifyEditor), new PropertyMetadata(false));

    public bool DisableZooming
    {
        get => (bool)GetValue(DisableZoomingProperty);
        set => SetValue(DisableZoomingProperty, value);
    }

    public static readonly DependencyProperty DisablePanningProperty = DependencyProperty.Register(
        nameof(DisablePanning), typeof(bool), typeof(NodifyEditor), new PropertyMetadata(false, OnAutoPanSettingsChanged));

    public bool DisablePanning
    {
        get => (bool)GetValue(DisablePanningProperty);
        set => SetValue(DisablePanningProperty, value);
    }

    public static readonly DependencyProperty DisableAutoPanningProperty = DependencyProperty.Register(
        nameof(DisableAutoPanning), typeof(bool), typeof(NodifyEditor), new PropertyMetadata(false, OnAutoPanSettingsChanged));

    public bool DisableAutoPanning
    {
        get => (bool)GetValue(DisableAutoPanningProperty);
        set => SetValue(DisableAutoPanningProperty, value);
    }

    public static readonly DependencyProperty IsPanningProperty = DependencyProperty.Register(
        nameof(IsPanning), typeof(bool), typeof(NodifyEditor), new PropertyMetadata(false, OnAutoPanSettingsChanged));

    public bool IsPanning
    {
        get => (bool)GetValue(IsPanningProperty);
        private set => SetValue(IsPanningProperty, value);
    }

    public static readonly DependencyProperty AutoPanEdgeDistanceProperty = DependencyProperty.Register(
        nameof(AutoPanEdgeDistance), typeof(double), typeof(NodifyEditor), new PropertyMetadata(15d, OnAutoPanSettingsChanged));

    public double AutoPanEdgeDistance
    {
        get => (double)GetValue(AutoPanEdgeDistanceProperty);
        set => SetValue(AutoPanEdgeDistanceProperty, value);
    }

    public static readonly DependencyProperty AutoPanSpeedProperty = DependencyProperty.Register(
        nameof(AutoPanSpeed), typeof(double), typeof(NodifyEditor), new PropertyMetadata(15d));

    public double AutoPanSpeed
    {
        get => (double)GetValue(AutoPanSpeedProperty);
        set => SetValue(AutoPanSpeedProperty, value);
    }

    public static readonly DependencyProperty BringIntoViewSpeedProperty = DependencyProperty.Register(
        nameof(BringIntoViewSpeed), typeof(double), typeof(NodifyEditor), new PropertyMetadata(1000d));

    public double BringIntoViewSpeed
    {
        get => (double)GetValue(BringIntoViewSpeedProperty);
        set => SetValue(BringIntoViewSpeedProperty, value);
    }

    public static readonly DependencyProperty BringIntoViewMaxDurationProperty = DependencyProperty.Register(
        nameof(BringIntoViewMaxDuration), typeof(double), typeof(NodifyEditor), new PropertyMetadata(1d));

    public double BringIntoViewMaxDuration
    {
        get => (double)GetValue(BringIntoViewMaxDurationProperty);
        set => SetValue(BringIntoViewMaxDurationProperty, value);
    }

    public static double FitToScreenExtentMargin { get; set; } = 30;
    public static bool AllowPanningCancellation { get; set; }
    public static double AutoPanningTickRate { get; set; } = 1;

    protected readonly ScaleTransform ScaleTransform = new();
    protected readonly TranslateTransform TranslateTransform = new();
    /// <summary>The panel realized by the items presenter in the current template.</summary>
    protected internal Panel? ItemsHost => ItemsPanelRoot;
    private FrameworkElement? _viewportRoot;
    private readonly RectangleGeometry _viewportClip = new();
    private double _requestedZoom = 1;
    private double _requestedMaximum = 2;
    private bool _coercing;
    private Point _initialPan;

    public event EventHandler<ViewportUpdatedEventArgs> ViewportUpdated
    {
        add => AddViewportUpdatedHandler(this, value);
        remove => RemoveViewportUpdatedHandler(this, value);
    }

    public static void AddViewportUpdatedHandler(UIElement target, EventHandler<ViewportUpdatedEventArgs> handler, bool handledEventsToo = false) =>
        EditorEventRoute<ViewportUpdatedEventArgs>.Add(target, handler, handledEventsToo);

    public static void RemoveViewportUpdatedHandler(UIElement target, EventHandler<ViewportUpdatedEventArgs> handler) =>
        EditorEventRoute<ViewportUpdatedEventArgs>.Remove(target, handler);

    private void InitializeViewport()
    {
        var transform = new TransformGroup();
        transform.Children.Add(ScaleTransform);
        transform.Children.Add(TranslateTransform);
        ViewportTransform = transform;
        SizeChanged += (_, _) => ResizeViewport();
        Unloaded += (_, _) =>
        {
            AbortCutting();
            StopAnimation();
            StopAutoPan();
            if (_panPointer != null)
                FinishPointerPan(true);
        };
    }

    protected override void OnApplyTemplate()
    {
        PendingConnectionSource?.AbortConnecting();
        AbortCutting();
        if (_viewportRoot?.Clip == _viewportClip)
            _viewportRoot.Clip = null;
        base.OnApplyTemplate();
        _viewportRoot = GetTemplateChild("PART_Viewport") as FrameworkElement;
        if (_viewportRoot != null)
            _viewportRoot.Clip = _viewportClip;
        AttachScrollBars();
        AttachSelectionRectangle();
        AttachPushedArea();
        AttachCuttingLine();
        AttachConnectionsHost();
        AttachDecoratorsHost();
    }

    private void ResizeViewport()
    {
        _viewportClip.Rect = new Rect(0, 0, ActualWidth, ActualHeight);
        ViewportSize = new Size(ActualWidth / ViewportZoom, ActualHeight / ViewportZoom);
        UpdateAutoPanTimer();
        OnViewportUpdated();
    }

    protected void OnViewportUpdated()
    {
        UpdateScrollBars();
        RefreshPushedArea();
        RefreshCuttingLineVisual();
        EditorEventRoute<ViewportUpdatedEventArgs>.Raise(this, new ViewportUpdatedEventArgs(this));
    }

    private static void OnExtentChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args) =>
        ((NodifyEditor)sender).UpdateScrollBars();

    private static void OnViewportSizeChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args) =>
        ((NodifyEditor)sender).UpdateScrollBars();

    private static void OnViewportLocationChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var editor = (NodifyEditor)sender;
        editor.UpdateTranslation();
        editor.OnViewportUpdated();
    }

    private void UpdateTranslation()
    {
        TranslateTransform.X = -ViewportLocation.X * ViewportZoom;
        TranslateTransform.Y = -ViewportLocation.Y * ViewportZoom;
    }

    // WinUI has no CoerceValueCallback. Keep the requested value while a limit temporarily overrides it.
    private void SetRequestedZoom(DependencyProperty property, double value)
    {
        if (property == ViewportZoomProperty)
            _requestedZoom = value;
        else if (property == MaxViewportZoomProperty)
            _requestedMaximum = value;
        SetValue(property, value);
    }

    private static void OnZoomValueChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var editor = (NodifyEditor)sender;
        if (editor._coercing)
            return;
        if (args.Property == ViewportZoomProperty)
            editor._requestedZoom = (double)args.NewValue;
        else if (args.Property == MaxViewportZoomProperty)
            editor._requestedMaximum = (double)args.NewValue;

        editor._coercing = true;
        try
        {
            double lowerBound = editor.ViewportZoomLowerBound;
            if (!(lowerBound > 0 && double.IsFinite(lowerBound)))
                lowerBound = DefaultMinViewportZoom;

            double requestedMinimum = editor.MinViewportZoom;
            double minimum = requestedMinimum > lowerBound ? requestedMinimum : lowerBound;
            double maximum = Math.Max(minimum, editor._requestedMaximum);
            double zoom = Math.Clamp(editor._requestedZoom, minimum, maximum);
            if (editor.MinViewportZoom != minimum)
                editor.SetValue(MinViewportZoomProperty, minimum);
            if (editor.MaxViewportZoom != maximum)
                editor.SetValue(MaxViewportZoomProperty, maximum);
            if (editor.ViewportZoom != zoom)
                editor.SetValue(ViewportZoomProperty, zoom);
        }
        finally
        {
            editor._coercing = false;
        }
        double effective = editor.ViewportZoom;
        if (editor.ScaleTransform.ScaleX == effective)
            return;
        editor.ScaleTransform.ScaleX = editor.ScaleTransform.ScaleY = effective;
        editor.DecoratorInverseScale.ScaleX = editor.DecoratorInverseScale.ScaleY = 1 / effective;
        // WPF recomputes translation on a location change, including the second phase of anchored zoom.
        editor.ResizeViewport();
    }

    public Point GetLocationInsideEditor(Point point, UIElement relativeTo)
    {
        if (ItemsHost is { } host)
            return relativeTo.TransformToVisual(host).TransformPoint(point);
        Point screen = relativeTo == this ? point : relativeTo.TransformToVisual(this).TransformPoint(point);
        return new Point((screen.X - TranslateTransform.X) / ViewportZoom, (screen.Y - TranslateTransform.Y) / ViewportZoom);
    }

    public Point GetLocationInsideEditor(PointerRoutedEventArgs args) =>
        GetLocationInsideEditor(args.GetCurrentPoint(this).Position, this);

    public Point GetLocationInsideEditor(DragEventArgs args) => GetLocationInsideEditor(args.GetPosition(this), this);

    private Point Center => new(ViewportLocation.X + ViewportSize.Width / 2, ViewportLocation.Y + ViewportSize.Height / 2);

    public void ZoomIn() => ZoomAtPosition(Math.Pow(2, 1d / 3), Center);
    public void ZoomOut() => ZoomAtPosition(Math.Pow(2, -1d / 3), Center);

    public void ZoomAtPosition(double zoom, Point location)
    {
        if (DisableZooming)
            return;
        double previous = ViewportZoom;
        ViewportZoom *= zoom;
        if (Math.Abs(previous - ViewportZoom) <= 0.001)
            return;
        double offset = 1 - previous / ViewportZoom;
        Point origin = ViewportLocation;
        ViewportLocation = new Point(origin.X + (location.X - origin.X) * offset, origin.Y + (location.Y - origin.Y) * offset);
    }

    public void BeginPanning() => BeginPanning(ViewportLocation);

    public void BeginPanning(Point location)
    {
        if (IsPanning)
            return;
        _initialPan = location;
        ViewportLocation = location;
        IsPanning = true;
    }

    public void UpdatePanning(Point amount) =>
        ViewportLocation = new Point(ViewportLocation.X - amount.X, ViewportLocation.Y - amount.Y);

    public void EndPanning() => IsPanning = false;

    public void CancelPanning()
    {
        if (AllowPanningCancellation && IsPanning)
            ViewportLocation = _initialPan;
        EndPanning();
    }

    public void FitToScreen(Rect? area = null)
    {
        Rect bounds = area ?? ItemsExtent;
        double width = bounds.Width + 2 * FitToScreenExtentMargin;
        double height = bounds.Height + 2 * FitToScreenExtentMargin;
        if (width <= 0 || height <= 0)
            return;
        var center = new Point(bounds.X + bounds.Width / 2, bounds.Y + bounds.Height / 2);
        ZoomAtPosition(Math.Min(ViewportSize.Width / width, ViewportSize.Height / height), center);
        BringIntoView(center, false);
    }

    public void BringIntoView(Rect area) => BringIntoView(new Point(area.X + area.Width / 2, area.Y + area.Height / 2));

    public void BringIntoView(Rect area, double offsetFromEdge = 32)
    {
        var origin = ViewportLocation;
        var size = ViewportSize;
        double left = area.Left - offsetFromEdge, right = area.Right + offsetFromEdge;
        double top = area.Top - offsetFromEdge, bottom = area.Bottom + offsetFromEdge;
        if (right < origin.X || bottom < origin.Y || left > origin.X + size.Width || top > origin.Y + size.Height)
        {
            BringIntoView(area);
            return;
        }
        double x = left < origin.X ? left : Math.Max(origin.X, right - size.Width);
        double y = top < origin.Y ? top : Math.Max(origin.Y, bottom - size.Height);
        if (x != origin.X || y != origin.Y)
            BringIntoView(new Point(x + size.Width / 2, y + size.Height / 2));
    }
}

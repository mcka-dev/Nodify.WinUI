using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Nodify.Events;
using Nodify.Interactivity;
using Windows.Foundation;

namespace Nodify;

/// <summary>Displays a graph connection and routes its interaction events.</summary>
[TemplatePart(Name = "PART_Path", Type = typeof(Path))]
public abstract partial class BaseConnection : Control, IKeyboardFocusTarget<FrameworkElement>
{
    private static readonly object DisconnectRoute = new();
    private static readonly object SplitRoute = new();
    private Path? _path;
    private Path? _outline;
    private Path? _focusOutline;
    private FrameworkElement? _label;
    private Border? _labelOutline;
    private Border? _labelBackground;
    private TextBlock? _labelText;
    private Point _labelCenter;
    private Rect? _layoutBounds;

    protected BaseConnection()
    {
        DefaultStyleKey = typeof(BaseConnection);
        InitializeGeometry();
        InputProcessor.AddSharedHandlers<BaseConnection>(this);
        InputProcessor.Attach(this);
        RegisterPropertyChangedCallback(ForegroundProperty, (_, _) => UpdatePresentation());
        Unloaded += (_, _) => InputProcessor.ResetHandlers();
        GotFocus += (_, _) => UpdateFocusVisual();
        LostFocus += (_, _) => UpdateFocusVisual();
    }

    public static bool PrioritizeBaseConnectionForSelection { get; set; } = true;
    public bool HasContextMenu => ContextFlyout != null || HasCustomContextMenu;
    public EditorGestures ActualGestures => Editor?.ActualGestures ?? EditorGestures.Mappings;
    public Rect Bounds => _layoutBounds ??= ConnectionHitGeometry.GetBounds(ConnectionGeometry);
    FrameworkElement IKeyboardFocusTarget<FrameworkElement>.Element => this;

    protected InputProcessor InputProcessor { get; } = new();
    internal ConnectionContainer? Container => FindAncestor<ConnectionContainer>();
    internal NodifyEditor? Editor => FindAncestor<NodifyEditor>();

    public event ConnectionEventHandler Disconnect
    {
        add => AddDisconnectHandler(this, value);
        remove => RemoveDisconnectHandler(this, value);
    }

    public event ConnectionEventHandler Split
    {
        add => AddSplitHandler(this, value);
        remove => RemoveSplitHandler(this, value);
    }

    public static void AddDisconnectHandler(UIElement target, ConnectionEventHandler handler, bool handledEventsToo = false)
        => EditorEventRoute<ConnectionEventArgs>.Add(target, handler.Invoke, handledEventsToo, DisconnectRoute);

    public static void RemoveDisconnectHandler(UIElement target, ConnectionEventHandler handler)
        => EditorEventRoute<ConnectionEventArgs>.Remove(target, handler.Invoke, DisconnectRoute);

    public static void AddSplitHandler(UIElement target, ConnectionEventHandler handler, bool handledEventsToo = false)
        => EditorEventRoute<ConnectionEventArgs>.Add(target, handler.Invoke, handledEventsToo, SplitRoute);

    public static void RemoveSplitHandler(UIElement target, ConnectionEventHandler handler)
        => EditorEventRoute<ConnectionEventArgs>.Remove(target, handler.Invoke, SplitRoute);

    public void SplitAtLocation(Point splitLocation)
    {
        var args = new ConnectionEventArgs(DataContext) { OriginalSource = this, SplitLocation = splitLocation };
        EditorEventRoute<ConnectionEventArgs>.Raise(this, args, SplitRoute);
        if (!args.Handled && SplitCommand?.CanExecute(splitLocation) == true)
            SplitCommand.Execute(splitLocation);
    }

    public void Remove()
    {
        var args = new ConnectionEventArgs(DataContext) { OriginalSource = this };
        EditorEventRoute<ConnectionEventArgs>.Raise(this, args, DisconnectRoute);
        if (!args.Handled && DisconnectCommand?.CanExecute(null) == true)
            DisconnectCommand.Execute(null);
    }

    /// <summary>Tests the rendered path at a point in the connection's coordinate space.</summary>
    public bool ContainsPoint(Point point) => IntersectsCut(point, point);

    /// <summary>Tests a line segment in the connection's coordinate space against its rendered path.</summary>
    public bool IntersectsCut(Point start, Point end)
    {
        var transform = _path == null ? null : TransformToVisual(_path);
        return ConnectionHitGeometry.Intersects(ConnectionGeometry,
            transform?.TransformPoint(start) ?? start, transform?.TransformPoint(end) ?? end,
            GetHitStrokeThickness(), includeFill: Fill != null || OutlineBrush != null,
            transform: Stretch == Stretch.None ? null : _path?.GeometryTransform);
    }

    private double GetHitStrokeThickness() =>
        OutlineBrush != null ? ConnectionOutlineStrokeThickness : Stroke != null ? StrokeThickness : 0;

    protected override void OnApplyTemplate()
    {
        if (_label != null)
            _label.SizeChanged -= OnLabelSizeChanged;
        base.OnApplyTemplate();
        _path = GetTemplateChild("PART_Path") as Path;
        _outline = GetTemplateChild("PART_Outline") as Path;
        _focusOutline = GetTemplateChild("PART_FocusOutline") as Path;
        _label = GetTemplateChild("PART_Label") as FrameworkElement;
        _labelOutline = GetTemplateChild("PART_LabelOutline") as Border;
        _labelBackground = GetTemplateChild("PART_LabelBackground") as Border;
        _labelText = GetTemplateChild("PART_LabelText") as TextBlock;
        if (_label != null)
            _label.SizeChanged += OnLabelSizeChanged;
        RebuildGeometry();
        UpdatePresentation();
        UpdateFocusVisual();
        PendingConnection.RefreshTargetVisual(this);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var desired = base.MeasureOverride(availableSize);
        var bounds = Bounds;
        double padding = Math.Max(0, GetHitStrokeThickness() / 2);
        return new Size(Math.Max(desired.Width, bounds.Right + padding),
            Math.Max(desired.Height, bounds.Bottom + padding));
    }

    private partial void ApplyGeometry(PathGeometry geometry, Point textPosition)
    {
        _layoutBounds = null;
        InvalidateMeasure();
        if (_path != null)
            _path.Data = geometry;
        UpdateOverlayGeometry(geometry);
        _labelCenter = textPosition;
        PositionLabel();
    }

    private void OnLabelSizeChanged(object sender, SizeChangedEventArgs args) => PositionLabel();

    private void PositionLabel()
    {
        if (_label == null)
            return;
        Canvas.SetLeft(_label, _labelCenter.X - _label.ActualWidth / 2);
        Canvas.SetTop(_label, _labelCenter.Y - _label.ActualHeight / 2);
    }

    internal void UpdateFocusVisual()
    {
        if (_focusOutline != null)
        {
            _focusOutline.Visibility = (Container?.FocusState ?? FocusState) != FocusState.Unfocused
                ? Visibility.Visible
                : Visibility.Collapsed;
            _focusOutline.Data = _focusOutline.Visibility == Visibility.Visible
                ? PathGeometryCopy.Create(ConnectionGeometry)
                : null;
        }
    }

    private void UpdateOverlayGeometry(PathGeometry geometry)
    {
        // A WinUI Geometry can have only one owning Path.
        if (_outline != null)
            _outline.Data = OutlineBrush != null ? PathGeometryCopy.Create(geometry) : null;
        if (_focusOutline?.Visibility == Visibility.Visible)
            _focusOutline.Data = PathGeometryCopy.Create(geometry);
    }

    internal void ProcessInputEvent(InputEventArgs e)
    {
        Editor?.UpdateInputLocation(e);
        InputProcessor.ProcessRoutedEvent(this, e);
    }

    internal void FocusConnection() => (Container as Control ?? this).Focus(FocusState.Pointer);

    private T? FindAncestor<T>() where T : DependencyObject
    {
        for (var parent = VisualTreeHelper.GetParent(this); parent != null; parent = VisualTreeHelper.GetParent(parent))
            if (parent is T result)
                return result;
        return null;
    }
}

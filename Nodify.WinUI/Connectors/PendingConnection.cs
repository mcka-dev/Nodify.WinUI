using System.Windows.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Nodify.Events;
using Windows.Foundation;

namespace Nodify;

/// <summary>Shows the transient connection between the source and its prospective target.</summary>
[TemplatePart(Name = ElementPreview, Type = typeof(FrameworkElement))]
[TemplatePart(Name = ElementHotKeys, Type = typeof(Canvas))]
public partial class PendingConnection : ContentControl
{
    protected const string ElementPreview = "PART_Preview";
    protected const string ElementHotKeys = "PART_HotKeys";

    public static readonly DependencyProperty SourceAnchorProperty = DependencyProperty.Register(
        nameof(SourceAnchor), typeof(Point), typeof(PendingConnection), new PropertyMetadata(default(Point)));
    public static readonly DependencyProperty TargetAnchorProperty = DependencyProperty.Register(
        nameof(TargetAnchor), typeof(Point), typeof(PendingConnection), new PropertyMetadata(default(Point), OnPreviewPlacementChanged));
    public static readonly DependencyProperty SourceProperty = DependencyProperty.Register(
        nameof(Source), typeof(object), typeof(PendingConnection), new PropertyMetadata(null));
    public static readonly DependencyProperty TargetProperty = DependencyProperty.Register(
        nameof(Target), typeof(object), typeof(PendingConnection), new PropertyMetadata(null));
    public static readonly DependencyProperty PreviewTargetProperty = DependencyProperty.Register(
        nameof(PreviewTarget), typeof(object), typeof(PendingConnection), new PropertyMetadata(null));
    public static readonly DependencyProperty EnablePreviewProperty = DependencyProperty.Register(
        nameof(EnablePreview), typeof(bool), typeof(PendingConnection), new PropertyMetadata(false, OnPreviewSettingsChanged));
    public static readonly DependencyProperty StrokeThicknessProperty = DependencyProperty.Register(
        nameof(StrokeThickness), typeof(double), typeof(PendingConnection), new PropertyMetadata(1d));
    public static readonly DependencyProperty StrokeDashArrayProperty = DependencyProperty.Register(
        nameof(StrokeDashArray), typeof(DoubleCollection), typeof(PendingConnection), new PropertyMetadata(null));
    public static readonly DependencyProperty StrokeProperty = DependencyProperty.Register(
        nameof(Stroke), typeof(Brush), typeof(PendingConnection), new PropertyMetadata(null));
    public static readonly DependencyProperty AllowOnlyConnectorsProperty = DependencyProperty.Register(
        nameof(AllowOnlyConnectors), typeof(bool), typeof(PendingConnection), new PropertyMetadata(true));
    public static readonly DependencyProperty EnableSnappingProperty = DependencyProperty.Register(
        nameof(EnableSnapping), typeof(bool), typeof(PendingConnection), new PropertyMetadata(false));
    public static readonly DependencyProperty DirectionProperty = DependencyProperty.Register(
        nameof(Direction), typeof(ConnectionDirection), typeof(PendingConnection), new PropertyMetadata(ConnectionDirection.Forward));
    public static readonly DependencyProperty IsVisibleProperty = DependencyProperty.Register(
        nameof(IsVisible), typeof(bool), typeof(PendingConnection), new PropertyMetadata(false, OnPendingVisibilityChanged));
    public static readonly DependencyProperty StartedCommandProperty = DependencyProperty.Register(
        nameof(StartedCommand), typeof(ICommand), typeof(PendingConnection), new PropertyMetadata(null));
    public static readonly DependencyProperty CompletedCommandProperty = DependencyProperty.Register(
        nameof(CompletedCommand), typeof(ICommand), typeof(PendingConnection), new PropertyMetadata(null));

    public static readonly DependencyProperty IsOverElementProperty = DependencyProperty.RegisterAttached(
        "IsOverElement", typeof(bool), typeof(PendingConnection), new PropertyMetadata(false,
            (sender, _) =>
            {
                if (sender is Control control)
                    RefreshTargetVisual(control);
            }));

    private FrameworkElement? _preview;
    private FrameworkElement? _connectionTarget;
    private Connector? _sourceConnector;

    public PendingConnection()
    {
        DefaultStyleKey = typeof(PendingConnection);
        IsTabStop = false;
        IsEnabled = false;
        IsHitTestVisible = false;
        Visibility = Visibility.Collapsed;
        Loaded += OnPendingLoaded;
        Unloaded += OnPendingUnloaded;
    }

    public Point SourceAnchor
    {
        get => (Point)GetValue(SourceAnchorProperty);
        set => SetValue(SourceAnchorProperty, value);
    }

    public Point TargetAnchor
    {
        get => (Point)GetValue(TargetAnchorProperty);
        set => SetValue(TargetAnchorProperty, value);
    }

    public object? Source
    {
        get => GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    public object? Target
    {
        get => GetValue(TargetProperty);
        set => SetValue(TargetProperty, value);
    }

    public object? PreviewTarget
    {
        get => GetValue(PreviewTargetProperty);
        set => SetValue(PreviewTargetProperty, value);
    }

    public bool EnablePreview
    {
        get => (bool)GetValue(EnablePreviewProperty);
        set => SetValue(EnablePreviewProperty, value);
    }

    public double StrokeThickness
    {
        get => (double)GetValue(StrokeThicknessProperty);
        set => SetValue(StrokeThicknessProperty, value);
    }

    public DoubleCollection? StrokeDashArray
    {
        get => (DoubleCollection?)GetValue(StrokeDashArrayProperty);
        set => SetValue(StrokeDashArrayProperty, value);
    }

    public Brush? Stroke
    {
        get => (Brush?)GetValue(StrokeProperty);
        set => SetValue(StrokeProperty, value);
    }

    public bool AllowOnlyConnectors
    {
        get => (bool)GetValue(AllowOnlyConnectorsProperty);
        set => SetValue(AllowOnlyConnectorsProperty, value);
    }

    public bool EnableSnapping
    {
        get => (bool)GetValue(EnableSnappingProperty);
        set => SetValue(EnableSnappingProperty, value);
    }

    public ConnectionDirection Direction
    {
        get => (ConnectionDirection)GetValue(DirectionProperty);
        set => SetValue(DirectionProperty, value);
    }

    public bool IsVisible
    {
        get => (bool)GetValue(IsVisibleProperty);
        set => SetValue(IsVisibleProperty, value);
    }

    public ICommand? StartedCommand
    {
        get => (ICommand?)GetValue(StartedCommandProperty);
        set => SetValue(StartedCommandProperty, value);
    }

    public ICommand? CompletedCommand
    {
        get => (ICommand?)GetValue(CompletedCommandProperty);
        set => SetValue(CompletedCommandProperty, value);
    }

    /// <summary>Allows preview hit testing during pointer movement; completion always resolves the target.</summary>
    public static bool EnableHitTesting { get; set; } = true;
    public static uint MaxHotKeys { get; set; } = 9;
    public static HotKeysDisplayMode HotKeysDisplayMode { get; set; } = HotKeysDisplayMode.Keyboard;

    protected NodifyEditor? Editor { get; private set; }

    public static bool GetIsOverElement(UIElement element) => (bool)element.GetValue(IsOverElementProperty);

    public static void SetIsOverElement(UIElement element, bool value) => element.SetValue(IsOverElementProperty, value);

    internal static void RefreshTargetVisual(Control control) =>
        VisualStateManager.GoToState(control, GetIsOverElement(control) ? "OverPendingConnection" : "NotOverPendingConnection", false);

    protected override void OnApplyTemplate()
    {
        _hotKeyCanvas?.Children.Clear();
        base.OnApplyTemplate();
        _preview = GetTemplateChild(ElementPreview) as FrameworkElement;
        _hotKeyCanvas = GetTemplateChild(ElementHotKeys) as Canvas;
        UpdatePreviewPlacement();
        RenderHotKeys();
    }

    private void OnPendingLoaded(object sender, RoutedEventArgs args)
    {
        for (var element = VisualTreeHelper.GetParent(this); element != null; element = VisualTreeHelper.GetParent(element))
        {
            if (element is NodifyEditor editor)
            {
                AttachEditor(editor);
                break;
            }
        }
    }

    private void OnPendingUnloaded(object sender, RoutedEventArgs args)
    {
        if (Editor is not { } editor)
            return;

        if (ReferenceEquals(editor.PendingConnectionOverlay, this))
        {
            editor.PendingConnectionOverlay = null;
            if (_sourceConnector is { } source)
                source.AbortConnecting();
        }

        ClearSession();
        Connector.RemovePendingConnectionStartedHandler(editor, OnPendingConnectionStarted);
        Connector.RemovePendingConnectionDragHandler(editor, OnPendingConnectionDrag);
        Connector.RemovePendingConnectionCompletedHandler(editor, OnPendingConnectionCompleted);
        Editor = null;
    }

    private void AttachEditor(NodifyEditor editor)
    {
        if (ReferenceEquals(Editor, editor))
            return;

        Editor = editor;
        editor.PendingConnectionOverlay = this;
        Connector.AddPendingConnectionStartedHandler(editor, OnPendingConnectionStarted);
        Connector.AddPendingConnectionDragHandler(editor, OnPendingConnectionDrag);
        Connector.AddPendingConnectionCompletedHandler(editor, OnPendingConnectionCompleted);
    }

    protected virtual void OnPendingConnectionStarted(object? sender, PendingConnectionEventArgs e)
    {
        if (e.Canceled || !ReferenceEquals(e.Source?.Editor, Editor) ||
            !ReferenceEquals(Editor?.PendingConnectionOverlay, this))
            return;

        e.Handled = true;
        Target = null;
        SourceAnchor = e.Anchor;
        TargetAnchor = GetEndpoint(e);
        Source = e.SourceConnector;
        e.Canceled = StartedCommand?.CanExecute(e.SourceConnector) == false;
        if (e.Canceled)
            return;

        _sourceConnector = e.Source;
        IsVisible = true;
        StartedCommand?.Execute(Source);
        if (EnablePreview)
            PreviewTarget = e.SourceConnector;
        if (e.Source is { } source)
            ShowHotKeys(source, e.IsKeyboardInitiated);
    }

    protected virtual void OnPendingConnectionDrag(object? sender, PendingConnectionEventArgs e)
    {
        if (!IsVisible || !ReferenceEquals(e.Source, _sourceConnector))
            return;

        e.Handled = true;
        var endpoint = GetEndpoint(e);
        TargetAnchor = endpoint;
        if (!EnableHitTesting)
            return;

        var target = FindConnectionTarget(endpoint);
        if (EnableSnapping && target is Connector connector)
        {
            connector.UpdateAnchor();
            TargetAnchor = connector.Anchor;
        }

        SetConnectionTarget(target);
        if (EnablePreview)
            PreviewTarget = target?.DataContext;
    }

    protected virtual void OnPendingConnectionCompleted(object? sender, PendingConnectionEventArgs e)
    {
        if (!IsVisible || !ReferenceEquals(e.Source, _sourceConnector))
            return;

        e.Handled = true;
        IsVisible = false;
        SetConnectionTarget(null);
        HideHotKeys();
        if (!e.Canceled)
        {
            Target = e.TargetConnector;
            if (CompletedCommand?.CanExecute(Target) == true)
                CompletedCommand.Execute(Target);
        }
        PreviewTarget = null;
    }

    private static Point GetEndpoint(PendingConnectionEventArgs e) => new(e.Anchor.X + e.OffsetX, e.Anchor.Y + e.OffsetY);

    public FrameworkElement? FindConnectionTarget(Point position) =>
        Editor is { } editor ? GetPotentialConnector(editor, position, AllowOnlyConnectors) : null;

    internal static FrameworkElement? GetPotentialConnector(NodifyEditor editor, Point position, bool allowOnlyConnectors)
    {
        ItemContainer? candidate = null;
        if (editor.ItemsPanelRoot is Panel host && host.XamlRoot?.Content is UIElement root)
        {
            var windowPosition = host.TransformToVisual(root).TransformPoint(position);
            foreach (var hit in VisualTreeHelper.FindElementsInHostCoordinates(windowPosition, host))
            {
                for (DependencyObject? current = hit; current != null && !ReferenceEquals(current, host);
                    current = VisualTreeHelper.GetParent(current))
                {
                    if (current is NodifyEditor)
                        break;
                    if (current is Connector connector && ReferenceEquals(connector.Editor, editor))
                        return connector;
                    if (!allowOnlyConnectors && candidate == null && current is ItemContainer item &&
                        ReferenceEquals(item.SelectionOwner, editor))
                        candidate = item;
                }
            }
        }
        return allowOnlyConnectors ? null : (FrameworkElement?)candidate ?? editor;
    }

    internal void ResetSession(Connector source)
    {
        if (ReferenceEquals(_sourceConnector, source))
            ClearSession();
    }

    private void ClearSession()
    {
        _sourceConnector = null;
        IsVisible = false;
        SetConnectionTarget(null);
        HideHotKeys();
        PreviewTarget = null;
    }

    private void SetConnectionTarget(FrameworkElement? target)
    {
        if (ReferenceEquals(target, _connectionTarget))
            return;
        if (_connectionTarget != null)
            SetIsOverElement(_connectionTarget, false);
        _connectionTarget = target;
        if (target != null)
            SetIsOverElement(target, true);
    }

    private static void OnPendingVisibilityChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args) =>
        ((PendingConnection)sender).Visibility = (bool)args.NewValue ? Visibility.Visible : Visibility.Collapsed;

    private static void OnPreviewSettingsChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var connection = (PendingConnection)sender;
        if (!(bool)args.NewValue)
            connection.PreviewTarget = null;
        connection.UpdatePreviewPlacement();
    }

    private static void OnPreviewPlacementChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args) =>
        ((PendingConnection)sender).UpdatePreviewPlacement();

    private void UpdatePreviewPlacement()
    {
        if (_preview == null)
            return;
        _preview.Visibility = EnablePreview ? Visibility.Visible : Visibility.Collapsed;
        Canvas.SetLeft(_preview, TargetAnchor.X);
        Canvas.SetTop(_preview, TargetAnchor.Y);
    }
}

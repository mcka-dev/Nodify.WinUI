using System;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Nodify.Events;
using Nodify.Automation;
using Nodify.Interactivity;
using Windows.Foundation;

namespace Nodify;

/// <summary>Hosts a connection visual and synchronizes its selection with the editor.</summary>
public partial class ConnectionContainer : ContentControl, IKeyboardFocusTarget<ConnectionContainer>
{
    private static readonly object SelectedRoute = new();
    private static readonly object UnselectedRoute = new();
    private SelectionType? _pendingSelection;
    private uint _pointerId;
    private ContentPresenter? _presenter;

    public static readonly DependencyProperty IsSelectableProperty = DependencyProperty.Register(
        nameof(IsSelectable), typeof(bool), typeof(ConnectionContainer), new PropertyMetadata(false));
    public static readonly DependencyProperty IsSelectedProperty = DependencyProperty.Register(
        nameof(IsSelected), typeof(bool), typeof(ConnectionContainer), new PropertyMetadata(false, OnSelectionChanged));

    public ConnectionContainer()
    {
        DefaultStyleKey = typeof(ConnectionContainer);
        GotFocus += (_, _) => (Connection as BaseConnection)?.UpdateFocusVisual();
        LostFocus += (_, _) => (Connection as BaseConnection)?.UpdateFocusVisual();
        Unloaded += (_, _) => _pendingSelection = null;
        AddHandler(PointerReleasedEvent, new PointerEventHandler(OnConnectionPointerReleased), true);
    }

    public ConnectionContainer(ConnectionsMultiSelector selector) : this() => Selector = selector;

    public ConnectionsMultiSelector? Selector { get; internal set; }
    public EditorGestures ActualGestures => Selector?.Editor?.ActualGestures ?? EditorGestures.Mappings;
    public Rect Bounds => Connection is BaseConnection path ? path.Bounds : new Rect(default, RenderSize);
    ConnectionContainer IKeyboardFocusTarget<ConnectionContainer>.Element => this;

    protected override AutomationPeer OnCreateAutomationPeer() => new ConnectionContainerAutomationPeer(this);

    public FrameworkElement? Connection
    {
        get
        {
            var raw = _presenter != null && VisualTreeHelper.GetChildrenCount(_presenter) > 0
                ? VisualTreeHelper.GetChild(_presenter, 0) as FrameworkElement
                : Content as FrameworkElement;
            return BaseConnection.PrioritizeBaseConnectionForSelection && raw != null
                ? FindBaseConnection(raw) ?? raw : raw;
        }
    }

    public bool IsSelectable
    {
        get => (bool)GetValue(IsSelectableProperty) || (Connection != null && BaseConnection.GetIsSelectable(Connection));
        set
        {
            SetValue(IsSelectableProperty, value);
            if (Connection is { } connection)
                BaseConnection.SetIsSelectable(connection, value);
            if (!value)
                IsSelected = false;
        }
    }

    public bool IsSelected
    {
        get => (bool)GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, value && IsSelectable);
    }

    public event EventHandler<ConnectionSelectionChangedEventArgs> Selected
    {
        add => EditorEventRoute<ConnectionSelectionChangedEventArgs>.Add(this, value, false, SelectedRoute);
        remove => EditorEventRoute<ConnectionSelectionChangedEventArgs>.Remove(this, value, SelectedRoute);
    }

    public event EventHandler<ConnectionSelectionChangedEventArgs> Unselected
    {
        add => EditorEventRoute<ConnectionSelectionChangedEventArgs>.Add(this, value, false, UnselectedRoute);
        remove => EditorEventRoute<ConnectionSelectionChangedEventArgs>.Remove(this, value, UnselectedRoute);
    }

    public void Select(SelectionType type)
    {
        if (!IsSelectable)
            return;

        if (type == SelectionType.Replace || (type == SelectionType.Append && Selector?.CanSelectMultipleItems == false))
        {
            if (Selector != null)
                Selector.Select(this);
            else
                IsSelected = true;
        }
        else
        {
            IsSelected = type == SelectionType.Invert ? !IsSelected : type == SelectionType.Append;
        }
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _presenter = GetTemplateChild("PART_Content") as ContentPresenter;
        Selector?.ApplyModelSelection(this);
    }

    protected override void OnPointerPressed(PointerRoutedEventArgs args)
    {
        base.OnPointerPressed(args);
        if (args.Handled)
            return;

        var input = new InputEventArgs(InputEventKind.PointerPressed, args);
        bool showMenu = args.GetCurrentPoint(this).Properties.PointerUpdateKind == PointerUpdateKind.RightButtonPressed &&
            (Connection?.ContextFlyout != null || (Connection as BaseConnection)?.HasContextMenu == true);
        var selection = ActualGestures.Connection.Selection;
        _pendingSelection = IsSelectable && selection.Select.Matches(this, input)
            ? selection.Match(this, input) ?? SelectionType.Replace
            : showMenu ? IsSelected ? SelectionType.Append : SelectionType.Replace : null;
        if (_pendingSelection == null)
            return;

        _pointerId = args.Pointer.PointerId;
        CapturePointer(args.Pointer);
        Focus(FocusState.Pointer);
        args.Handled = true;
    }

    private void OnConnectionPointerReleased(object sender, PointerRoutedEventArgs args)
    {
        if (_pointerId != args.Pointer.PointerId || _pendingSelection is not { } selection)
            return;

        _pendingSelection = null;
        ReleasePointerCapture(args.Pointer);
        if (args.GetCurrentPoint(this).Properties.PointerUpdateKind != PointerUpdateKind.RightButtonReleased ||
            !IsSelected || (Connection?.ContextFlyout == null && (Connection as BaseConnection)?.HasContextMenu != true))
            Select(selection);
        args.Handled = true;
    }

    protected override void OnPointerCaptureLost(PointerRoutedEventArgs args)
    {
        base.OnPointerCaptureLost(args);
        if (_pointerId == args.Pointer.PointerId)
            _pendingSelection = null;
    }

    internal void AcceptConnectionSelection(bool selected)
    {
        if (selected != IsSelected)
            IsSelected = selected;
    }

    private static void OnSelectionChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var container = (ConnectionContainer)sender;
        bool selected = (bool)args.NewValue;
        if (selected && !container.IsSelectable)
        {
            container.SetValue(IsSelectedProperty, false);
            return;
        }

        BaseConnection.SetIsSelected(container.Connection, selected);
        container.Selector?.OnContainerSelectionChanged(container, selected);
        GraphSelectionItemAutomationPeer.NotifySelectionChanged(container, (bool)args.OldValue, selected);
        EditorEventRoute<ConnectionSelectionChangedEventArgs>.Raise(
            container, new(container, selected), selected ? SelectedRoute : UnselectedRoute);
    }

    private static BaseConnection? FindBaseConnection(DependencyObject candidate)
    {
        if (candidate is BaseConnection connection)
            return connection;
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(candidate); i++)
            if (FindBaseConnection(VisualTreeHelper.GetChild(candidate, i)) is { } nested)
                return nested;
        return null;
    }
}

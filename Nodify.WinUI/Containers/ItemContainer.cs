using System;
using System.Numerics;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Nodify.Events;
using Nodify.Interactivity;
using Windows.Foundation;

namespace Nodify;

/// <summary>Positions graph content and handles pointer selection and drag.</summary>
public partial class ItemContainer : ContentControl, INodifyCanvasItem
{
    public static readonly DependencyProperty LocationProperty = DependencyProperty.Register(
        nameof(Location), typeof(Point), typeof(ItemContainer), new PropertyMetadata(default(Point), OnLocationChanged));

    public static readonly DependencyProperty IsSelectedProperty = DependencyProperty.Register(
        nameof(IsSelected), typeof(bool), typeof(ItemContainer), new PropertyMetadata(false, OnIsSelectedChanged));
    public static readonly DependencyProperty IsPreviewingLocationProperty = DependencyProperty.Register(
        nameof(IsPreviewingLocation), typeof(bool), typeof(ItemContainer), new PropertyMetadata(false));

    public static readonly DependencyProperty HasCustomContextMenuProperty = DependencyProperty.Register(
        nameof(HasCustomContextMenu), typeof(bool), typeof(ItemContainer), new PropertyMetadata(false));

    private uint? _pointerId;
    private NodifyEditor? _dragEditor;
    private Point _pressPosition;
    private SelectionType? _pointerSelection;
    private bool _canDrag;
    private PointerUpdateKind _releaseButton;
    private Point _previewOffset;
    private Vector3 _translationBeforeDrag;
    private bool _dragging;
    internal GroupingNode? GroupingContent { get; set; }

    public ItemContainer()
    {
        DefaultStyleKey = typeof(ItemContainer);
        InitializeInput();
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        UpdateSelectionVisual();
        PendingConnection.RefreshTargetVisual(this);
    }

    private void UpdateSelectionVisual() =>
        VisualStateManager.GoToState(this, (IsPreviewingSelection ?? IsSelected) ? "Selected" : "Unselected", false);

    public Point Location
    {
        get => (Point)GetValue(LocationProperty);
        set => SetValue(LocationProperty, value);
    }

    public bool IsSelected
    {
        get => (bool)GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, value);
    }

    public bool IsPreviewingLocation
    {
        get => (bool)GetValue(IsPreviewingLocationProperty);
        protected internal set => SetValue(IsPreviewingLocationProperty, value);
    }

    /// <summary>Gets or sets whether the container uses a consumer-provided context menu.</summary>
    public bool HasCustomContextMenu
    {
        get => (bool)GetValue(HasCustomContextMenuProperty);
        set => SetValue(HasCustomContextMenuProperty, value);
    }

    /// <summary>Gets whether the container has a context flyout or a consumer-provided context menu.</summary>
    public bool HasContextMenu => ContextFlyout != null || HasCustomContextMenu;

    /// <summary>
    /// Gets or sets whether right-clicking a selected container keeps the current selection even without a context menu.
    /// </summary>
    public static bool PreserveSelectionOnRightClick { get; set; }

    private bool KeepsRightClickSelection => HasContextMenu || PreserveSelectionOnRightClick;

    public event PreviewLocationChanged? PreviewLocationChanged;

    protected internal void OnPreviewLocationChanged(Point newLocation)
    {
        IsPreviewingLocation = true;
        PreviewLocationChanged?.Invoke(newLocation);
    }

    public event EventHandler<LocationChangedEventArgs> LocationChanged
    {
        add => AddLocationChangedHandler(this, value);
        remove => RemoveLocationChangedHandler(this, value);
    }

    public static void AddLocationChangedHandler(UIElement target, EventHandler<LocationChangedEventArgs> handler, bool handledEventsToo = false) =>
        EditorEventRoute<LocationChangedEventArgs>.Add(target, handler, handledEventsToo);

    public static void RemoveLocationChangedHandler(UIElement target, EventHandler<LocationChangedEventArgs> handler) =>
        EditorEventRoute<LocationChangedEventArgs>.Remove(target, handler);

    private static void OnLocationChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var item = (ItemContainer)sender;
        var location = (Point)args.NewValue;
        item.IsPreviewingLocation = false;
        item.PositionAt(location);
        EditorEventRoute<LocationChangedEventArgs>.Raise(item, new LocationChangedEventArgs(item, (Point)args.OldValue, location));
    }

    internal Point PreviewLocation => new(Location.X + _previewOffset.X, Location.Y + _previewOffset.Y);

    internal void SetPreviewOffset(Point offset)
    {
        if (_previewOffset == offset)
            return;
        if (_previewOffset == default)
            _translationBeforeDrag = Translation;
        _previewOffset = offset;
        // Translation is a WinUI composition property. Drag previews preserve the template's
        // RenderTransform and the graph extent without arranging every node on each move.
        Translation = _translationBeforeDrag + new Vector3((float)offset.X, (float)offset.Y, 0);
    }

    private void PositionAt(Point location)
    {
        if (SelectionOwner?.IsBulkUpdatingItems != true &&
            Microsoft.UI.Xaml.Media.VisualTreeHelper.GetParent(this) is NodifyCanvas panel)
            panel.InvalidateArrange();
        Canvas.SetLeft(this, location.X);
        Canvas.SetTop(this, location.Y);
    }

    internal void HandlePointerPressed(PointerRoutedEventArgs e)
    {
        if (_pointerId.HasValue || e.Handled || ItemsControl.ItemsControlFromItemContainer(this) is not NodifyEditor editor)
            return;

        if (editor.IsConnectingInteractively)
            return;

        var point = e.GetCurrentPoint(editor);
        var input = new InputEventArgs(InputEventKind.PointerPressed, e);
        var gestures = editor.ActualGestures.ItemContainer;
        if (!IsSelectableLocation(e.GetCurrentPoint(this).Position))
            return;
        SelectionType? type = gestures.Selection.Select.Matches(this, input)
            ? gestures.Selection.Match(this, input) ?? SelectionType.Replace : null;
        if (type is null && point.Properties.PointerUpdateKind == PointerUpdateKind.RightButtonPressed && KeepsRightClickSelection)
            type = IsSelected ? SelectionType.Append : SelectionType.Replace;

        bool canDrag = IsDraggable && gestures.Drag.Matches(this, input);
        if ((!type.HasValue && !canDrag) || !CapturePointer(e.Pointer))
            return;

        _pointerSelection = type;
        _canDrag = canDrag;
        _dragEditor = editor;
        _pointerId = e.Pointer.PointerId;
        _pressPosition = editor.GetLocationInsideEditor(point.Position, editor);
        editor.TrackDragPointer(this, point.Position);
        _releaseButton = MouseGesture.ReleaseFor(point.Properties.PointerUpdateKind);
        Focus(FocusState.Pointer);
        e.Handled = true;
    }

    internal void HandlePointerMoved(PointerRoutedEventArgs e)
    {
        if (_pointerId != e.Pointer.PointerId || _dragEditor == null)
            return;

        var current = e.GetCurrentPoint(_dragEditor);
        // WinUI reports intermediate mouse button transitions as PointerMoved while another button is down.
        if (current.Properties.PointerUpdateKind == _releaseButton)
        {
            CompleteGesture(e);
            return;
        }
        if (_dragging && NodifyEditor.AllowDraggingCancellation &&
            current.Properties.PointerUpdateKind == PointerUpdateKind.RightButtonReleased &&
            _dragEditor.ActualGestures.ItemContainer.CancelAction.Matches(this, new InputEventArgs(InputEventKind.PointerMoved, e)))
        {
            ClearDrag();
            ReleasePointerCapture(e.Pointer);
            e.Handled = true;
            return;
        }
        if (current.Properties.PointerUpdateKind != PointerUpdateKind.Other)
            return;

        _dragEditor.TrackDragPointer(this, current.Position);
        e.Handled = UpdatePreview(_dragEditor.MouseLocation);
    }

    internal bool UpdatePreview(Point graphPoint)
    {
        double dx = graphPoint.X - _pressPosition.X;
        double dy = graphPoint.Y - _pressPosition.Y;
        if (!_dragging)
        {
            double threshold = NodifyEditor.MouseActionSuppressionThreshold;
            if (dx * dx + dy * dy <= threshold * threshold || _dragEditor == null || !_canDrag || !IsDraggable)
                return false;
            _dragging = true;
            _pressPosition = graphPoint;
            if (!IsSelected)
                Select(_pointerSelection is null or SelectionType.Remove ? SelectionType.Replace : _pointerSelection.Value);
            _dragEditor.BeginDragging();
            return true;
        }
        _pressPosition = graphPoint;
        _dragEditor?.UpdateDragging(new Point(dx, dy));
        return true;
    }

    internal void HandlePointerReleased(PointerRoutedEventArgs e)
    {
        if (_pointerId != e.Pointer.PointerId || e.GetCurrentPoint(this).Properties.PointerUpdateKind != _releaseButton)
            return;
        CompleteGesture(e);
    }

    private void CompleteGesture(PointerRoutedEventArgs e)
    {
        if (_dragging)
        {
            _dragging = false;
            _dragEditor!.EndDragging();
        }
        else if (_pointerSelection is { } selection &&
            !(_releaseButton == PointerUpdateKind.RightButtonReleased && IsSelected && KeepsRightClickSelection))
        {
            Select(selection);
        }
        ClearDrag();
        ReleasePointerCapture(e.Pointer);
        e.Handled = true;
    }

    internal void HandlePointerCanceled(PointerRoutedEventArgs e)
    {
        if (_pointerId == e.Pointer.PointerId)
        {
            ClearDrag();
            ReleasePointerCapture(e.Pointer);
        }
    }

    internal void HandlePointerCaptureLost(PointerRoutedEventArgs e)
    {
        if (_pointerId == e.Pointer.PointerId)
        {
            if (_dragging)
            {
                _dragging = false;
                _dragEditor?.EndDragging();
            }
            ClearDrag();
        }
    }

    internal void HandleKeyUp(KeyRoutedEventArgs e)
    {
        if (_dragging && NodifyEditor.AllowDraggingCancellation &&
            _dragEditor?.ActualGestures.ItemContainer.CancelAction.Matches(this, new InputEventArgs(InputEventKind.KeyUp, e)) == true)
        {
            ClearDrag();
            ReleasePointerCaptures();
            e.Handled = true;
        }
    }

    internal void HandleKeyDown(KeyRoutedEventArgs e)
    {
        if (IsSelected && GroupingContent is { } group && XamlRoot is { } root &&
            ReferenceEquals(FocusManager.GetFocusedElement(root), this) &&
            group.ActualGestures.GroupingNode.ToggleContentSelection.Matches(this, new InputEventArgs(InputEventKind.KeyDown, e)))
        {
            group.ToggleContentSelection();
            e.Handled = true;
        }
    }

    private void ClearDrag()
    {
        if (_dragging)
            _dragEditor?.CancelDragging();
        _dragEditor?.StopAutoPan();
        _pointerId = null;
        _dragEditor = null;
        _canDrag = false;
        _pointerSelection = null;
        _dragging = false;
    }

}

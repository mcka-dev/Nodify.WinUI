using System;
using DispatcherQueueTimer = Microsoft.UI.Dispatching.DispatcherQueueTimer;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Nodify.Interactivity;
using Windows.Foundation;

namespace Nodify;

public partial class NodifyEditor
{
    private Pointer? _panPointer;
    private PointerUpdateKind _panRelease;
    private UIElement? _toggleRoot;
    private PointerEventHandler? _toggleHandler;
    private bool _endingToggle;
    private Point _previousPointer;
    private ItemContainer? _autoPanItem;
    private Connector? _autoPanConnector;
    private Point _autoPanPointer;
    private DispatcherQueueTimer? _autoPanTimer;
    private bool _trackingSelectionPointer;
    private Action<Point>? _autoPanPush;

    internal void HandlePointerPressed(PointerRoutedEventArgs e)
    {
        var point = e.GetCurrentPoint(this);
        var button = point.Properties.PointerUpdateKind;
        if (e.Handled || DisablePanning || IsPanning || (IsSelecting && !EditorState.AllowPanningWhileSelecting) ||
            (IsCutting && !EditorState.AllowPanningWhileCutting) ||
            (IsPushingItems && !EditorState.AllowPanningWhilePushingItems) || _panPointer != null ||
            !ActualGestures.Editor.Pan.Matches(this, new InputEventArgs(InputEventKind.PointerPressed, e)) || !CapturePointer(e.Pointer))
            return;

        _panPointer = e.Pointer;
        _panRelease = MouseGesture.ReleaseFor(button);
        _previousPointer = point.Position;
        Focus(FocusState.Pointer);
        BeginPanning();
        e.Handled = true;
    }

    internal void HandlePointerMoved(PointerRoutedEventArgs e)
    {
        var point = e.GetCurrentPoint(this);
        if (_panPointer?.PointerId != e.Pointer.PointerId || _toggleRoot != null)
            return;

        if (point.Properties.PointerUpdateKind == _panRelease)
            HandlePanRelease();
        else if (AllowPanningCancellation && point.Properties.PointerUpdateKind == PointerUpdateKind.RightButtonReleased &&
            ActualGestures.Editor.CancelAction.Matches(this, new InputEventArgs(InputEventKind.PointerMoved, e)))
            FinishPointerPan(true);
        else if (point.Properties.PointerUpdateKind == PointerUpdateKind.Other)
        {
            MovePointerPan(point.Position);
        }
        e.Handled = true;
    }

    internal void HandlePointerReleased(PointerRoutedEventArgs e)
    {
        if (_toggleRoot == null && _panPointer?.PointerId == e.Pointer.PointerId && e.GetCurrentPoint(this).Properties.PointerUpdateKind == _panRelease)
        {
            HandlePanRelease();
            e.Handled = true;
        }
    }

    internal void HandlePointerCaptureLost(PointerRoutedEventArgs e)
    {
        if (_panPointer?.PointerId != e.Pointer.PointerId || (_toggleRoot != null && !_endingToggle))
            return;
        // WinUI can release native capture before dispatching the button-up override.
        if (EditorState.EnableToggledPanningMode && !_endingToggle &&
            e.GetCurrentPoint(this).Properties.PointerUpdateKind == _panRelease)
            HandlePanRelease();
        else
            FinishPointerPan(false);
    }

    internal void HandlePointerCanceled(PointerRoutedEventArgs e)
    {
        if (_panPointer?.PointerId == e.Pointer.PointerId)
            FinishPointerPan(true);
    }

    private void MovePointerPan(Point position)
    {
        UpdatePanning(new Point((position.X - _previousPointer.X) / ViewportZoom,
            (position.Y - _previousPointer.Y) / ViewportZoom));
        _previousPointer = position;
        MouseLocation = GetLocationInsideEditor(position, this);
    }

    private void HandlePanRelease()
    {
        if (!EditorState.EnableToggledPanningMode || _endingToggle)
        {
            FinishPointerPan(false);
            return;
        }

        // XAML releases native pointer capture on button-up. Observe hover and the
        // concluding click across this window for the button-free phase of a toggle.
        if (_toggleRoot == null && XamlRoot?.Content is UIElement root)
        {
            _toggleRoot = root;
            _toggleHandler ??= OnTogglePointer;
            root.AddHandler(PointerMovedEvent, _toggleHandler, true);
            root.AddHandler(PointerPressedEvent, _toggleHandler, true);
            root.AddHandler(PointerReleasedEvent, _toggleHandler, true);
        }
    }

    private void OnTogglePointer(object sender, PointerRoutedEventArgs e)
    {
        if (e.Pointer.PointerId != _panPointer?.PointerId)
            return;
        var point = e.GetCurrentPoint(this);
        var update = point.Properties.PointerUpdateKind;
        if (update == PointerUpdateKind.Other)
            MovePointerPan(point.Position);
        else if (!_endingToggle && MouseGesture.ReleaseFor(update) != PointerUpdateKind.Other &&
            ActualGestures.Editor.Pan.Matches(this, new InputEventArgs(InputEventKind.PointerPressed, e)))
        {
            _endingToggle = true;
            _panRelease = MouseGesture.ReleaseFor(update);
            CapturePointer(e.Pointer);
        }
        else if (_endingToggle && update == _panRelease)
            FinishPointerPan(false);
        else
            return;
        e.Handled = true;
    }

    protected override void OnLostFocus(RoutedEventArgs e)
    {
        base.OnLostFocus(e);
        if (_toggleRoot != null && ReferenceEquals(e.OriginalSource, this) && FocusState == FocusState.Unfocused)
            FinishPointerPan(false);
    }

    internal void HandleKeyUp(KeyRoutedEventArgs e)
    {
        if (_panPointer != null && AllowPanningCancellation &&
            ActualGestures.Editor.CancelAction.Matches(this, new InputEventArgs(InputEventKind.KeyUp, e)))
        {
            FinishPointerPan(true);
            e.Handled = true;
        }
    }

    internal void HandleKeyDown(KeyRoutedEventArgs e)
    {
        if (e.Handled)
            return;
        var gestures = ActualGestures.Editor;
        var input = new InputEventArgs(InputEventKind.KeyDown, e);
        if (gestures.ZoomIn.Matches(this, input) && ViewportZoom < MaxViewportZoom)
            ZoomIn();
        else if (gestures.ZoomOut.Matches(this, input) && ViewportZoom > MinViewportZoom)
            ZoomOut();
        else if (gestures.ResetViewport.Matches(this, input) && !DisablePanning)
            ResetViewport();
        else if (gestures.FitToScreen.Matches(this, input) && Items.Count > 0)
            FitToScreen();
        else
            return;
        e.Handled = true;
    }

    private void FinishPointerPan(bool cancel)
    {
        var pointer = _panPointer;
        _panPointer = null;
        if (_toggleRoot != null)
        {
            _toggleRoot.RemoveHandler(PointerMovedEvent, _toggleHandler);
            _toggleRoot.RemoveHandler(PointerPressedEvent, _toggleHandler);
            _toggleRoot.RemoveHandler(PointerReleasedEvent, _toggleHandler);
            _toggleRoot = null;
        }
        _endingToggle = false;
        if (cancel)
            CancelPanning();
        else
            EndPanning();
        if (pointer != null)
            ReleasePointerCapture(pointer);
    }

    internal void TrackDragPointer(ItemContainer item, Point position)
    {
        _autoPanConnector = null;
        _trackingSelectionPointer = false;
        _autoPanPush = null;
        MouseLocation = GetLocationInsideEditor(position, this);
        _autoPanPointer = position;
        _autoPanItem = item;
        UpdateAutoPanTimer();
    }

    internal void TrackSelectionPointer(Point position)
    {
        _autoPanConnector = null;
        _trackingSelectionPointer = true;
        _autoPanPush = null;
        _autoPanItem = null;
        _autoPanPointer = position;
        MouseLocation = GetLocationInsideEditor(position, this);
        UpdateAutoPanTimer();
    }

    internal void TrackPushPointer(Point position, Action<Point> onAutoPan)
    {
        _autoPanConnector = null;
        _autoPanItem = null;
        _trackingSelectionPointer = false;
        _autoPanPush = onAutoPan;
        _autoPanPointer = position;
        MouseLocation = GetLocationInsideEditor(position, this);
        UpdateAutoPanTimer();
    }

    internal void TrackConnectionPointer(Connector connector, Point position)
    {
        _autoPanConnector = connector;
        _autoPanItem = null;
        _trackingSelectionPointer = false;
        _autoPanPush = null;
        _autoPanPointer = position;
        UpdateAutoPanTimer();
    }

    private bool HasCapturedConnection => _autoPanConnector is
        { IsPendingConnection: true, PointerCaptures: { Count: > 0 } };

    private static void OnAutoPanSettingsChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args) =>
        ((NodifyEditor)sender).UpdateAutoPanTimer();

    private void UpdateAutoPanTimer()
    {
        if ((_autoPanItem == null && !_trackingSelectionPointer && _autoPanPush == null && !HasCapturedConnection) || DisableAutoPanning || DisablePanning || IsPanning ||
            (EdgeDirection(_autoPanPointer.X, ActualWidth) == 0 && EdgeDirection(_autoPanPointer.Y, ActualHeight) == 0))
        {
            _autoPanTimer?.Stop();
            return;
        }
        if (_autoPanTimer == null)
        {
            _autoPanTimer = DispatcherQueue.CreateTimer();
            _autoPanTimer.Tick += AutoPanTick;
        }
        if (!_autoPanTimer.IsRunning)
        {
            _autoPanTimer.Interval = TimeSpan.FromMilliseconds(Math.Max(1, AutoPanningTickRate));
            _autoPanTimer.Start();
        }
    }

    private int EdgeDirection(double value, double size) => value <= AutoPanEdgeDistance ? -1 : value >= size - AutoPanEdgeDistance ? 1 : 0;

    private void AutoPanTick(DispatcherQueueTimer sender, object args)
    {
        if ((_autoPanItem == null && !(_trackingSelectionPointer && IsSelecting) && _autoPanPush == null && !HasCapturedConnection) ||
            DisableAutoPanning || DisablePanning || IsPanning)
        {
            _autoPanTimer?.Stop();
            return;
        }
        double step = Math.Min(AutoPanSpeed, AutoPanSpeed * AutoPanningTickRate) / (ViewportZoom * 2);
        ViewportLocation = new Point(ViewportLocation.X + EdgeDirection(_autoPanPointer.X, ActualWidth) * step,
            ViewportLocation.Y + EdgeDirection(_autoPanPointer.Y, ActualHeight) * step);
        MouseLocation = GetLocationInsideEditor(_autoPanPointer, this);
        if (_trackingSelectionPointer)
            UpdateSelection(MouseLocation);
        else if (_autoPanPush != null)
            _autoPanPush(MouseLocation);
        else if (HasCapturedConnection)
            _autoPanConnector!.UpdatePendingConnection(MouseLocation);
        else
            _autoPanItem?.UpdatePreview(MouseLocation);
    }

    internal void StopAutoPan()
    {
        _autoPanItem = null;
        _autoPanConnector = null;
        _trackingSelectionPointer = false;
        _autoPanPush = null;
        if (_autoPanTimer != null)
        {
            _autoPanTimer.Stop();
            _autoPanTimer.Tick -= AutoPanTick;
            _autoPanTimer = null;
        }
    }
}

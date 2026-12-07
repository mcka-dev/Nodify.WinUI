using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;

namespace Nodify.Interactivity;

/// <summary>Runs a WinUI pointer or keyboard drag from its starting gesture through completion or cancellation.</summary>
public abstract class DragState<TElement>(TElement element) : InputElementState<TElement>(element) where TElement : FrameworkElement
{
    private Pointer? _pointer;
    private InputEventArgs _lastInput;
    private Point _initialPosition;
    private bool _toggleEnding;
    private bool _watchFocus;
    private UIElement? _hoverRoot;
    private PointerEventHandler? _rootPressed;
    private PointerEventHandler? _rootReleased;
    private PointerEventHandler? _rootMoved;

    protected abstract InputGesture DragGesture { get; }
    protected virtual InputGesture? CancelGesture => null;
    protected virtual bool HasContextMenu => Element.ContextFlyout != null;
    protected virtual bool CanBegin => true;
    protected virtual bool CanCancel => true;
    protected virtual bool IsToggle => false;
    protected UIElement PositionElement { get; set; } = element;
    protected internal bool IsDragging { get; private set; }

    public override void HandleEvent(InputEventArgs e)
    {
        if (_hoverRoot != null && e.Kind is InputEventKind.PointerMoved or InputEventKind.PointerPressed or InputEventKind.PointerReleased)
            return;
        ProcessDragInput(e);
    }

    private void ProcessDragInput(InputEventArgs e)
    {
        if (!IsDragging)
        {
            if (!e.Handled && IsInputEventPressed(e) && CanBegin && MatchesDragGesture(e))
                BeginDrag(e, dispatchInput: true);
            return;
        }

        if (e.PointerArgs is { } args && _pointer != null && args.Pointer.PointerId != _pointer.PointerId)
            return;
        _lastInput = e;

        bool released = IsInputEventReleased(e);
        if (e.Kind == InputEventKind.PointerCanceled && _pointer != null)
            Finish(e, cancel: true);
        else if (IsInputCaptureLost(e) && _pointer != null)
        {
            if (IsToggle && !_toggleEnding && (_hoverRoot != null || (released && MatchesDragGesture(e))))
                WatchReleasedPointer();
            else
                Finish(e, cancel: false);
        }
        else if (IsToggle && !_toggleEnding && IsInputEventPressed(e) && MatchesDragGesture(e))
        {
            _toggleEnding = true;
            CaptureInput(e);
            e.Handled = true;
            base.HandleEvent(e);
        }
        else if (released && MatchesDragGesture(e))
        {
            if (IsToggle && !_toggleEnding)
            {
                WatchReleasedPointer();
                e.Handled = true;
            }
            else
            {
                bool contextClick = IsContextClick(e);
                Finish(e, cancel: contextClick, consume: !contextClick);
            }
        }
        else if (released && CanCancel && CancelGesture?.Matches(Element, e) == true)
            Finish(e, cancel: true);
        else
            base.HandleEvent(e);
    }

    internal bool BeginDrag(InputEventArgs e, bool dispatchInput)
    {
        if (IsDragging || !CanCaptureInput(e) || !CaptureInput(e))
            return false;

        _pointer = e.PointerArgs?.Pointer;
        _lastInput = e;
        _initialPosition = GetInitialPosition(e);
        IsDragging = true;
        RequiresInputCapture = IsToggle;
        try
        {
            if (dispatchInput)
                base.HandleEvent(e);
            if (IsDragging)
            {
                OnBegin(e);
                if (IsDragging)
                {
                    Element.Focus(e.KeyArgs == null ? FocusState.Pointer : FocusState.Keyboard);
                    if (e.KeyArgs != null)
                        WatchFocus();
                    e.Handled = true;
                }
            }
        }
        catch
        {
            ClearSession();
            throw;
        }
        return true;
    }

    private void Finish(InputEventArgs e, bool cancel, bool consume = true, bool dispatchInput = true)
    {
        var pointer = EndSession();
        try
        {
            if (dispatchInput)
                base.HandleEvent(e);
            if (cancel)
                OnCancel(e);
            else
                OnEnd(e);
            if (consume)
                e.Handled = true;
        }
        finally
        {
            if (pointer != null)
                Element.ReleasePointerCapture(pointer);
        }
    }

    protected override void OnInputReset()
    {
        if (IsDragging)
            Finish(_lastInput, cancel: true, consume: false, dispatchInput: false);
    }

    internal void ClearSession()
    {
        if (EndSession() is { } pointer)
            Element.ReleasePointerCapture(pointer);
    }

    private Pointer? EndSession()
    {
        var pointer = _pointer;
        _pointer = null;
        _lastInput = default;
        _toggleEnding = false;
        IsDragging = false;
        RequiresInputCapture = false;
        if (_hoverRoot != null)
        {
            _hoverRoot.RemoveHandler(UIElement.PointerPressedEvent, _rootPressed);
            _hoverRoot.RemoveHandler(UIElement.PointerReleasedEvent, _rootReleased);
            _hoverRoot.RemoveHandler(UIElement.PointerMovedEvent, _rootMoved);
            _hoverRoot = null;
        }
        if (_watchFocus)
        {
            Element.LostFocus -= OnSessionLostFocus;
            _watchFocus = false;
        }
        return pointer;
    }

    private void WatchReleasedPointer()
    {
        // WinUI releases native capture on button-up. A toggle continues within the same root.
        if (_pointer == null || _hoverRoot != null || Element.XamlRoot?.Content is not UIElement root)
            return;
        _hoverRoot = root;
        _rootPressed ??= (_, e) => OnRootPointer(InputEventKind.PointerPressed, e);
        _rootReleased ??= (_, e) => OnRootPointer(InputEventKind.PointerReleased, e);
        _rootMoved ??= (_, e) => OnRootPointer(InputEventKind.PointerMoved, e);
        root.AddHandler(UIElement.PointerPressedEvent, _rootPressed, true);
        root.AddHandler(UIElement.PointerReleasedEvent, _rootReleased, true);
        root.AddHandler(UIElement.PointerMovedEvent, _rootMoved, true);
        WatchFocus();
    }

    private void WatchFocus()
    {
        if (_watchFocus)
            return;
        Element.LostFocus += OnSessionLostFocus;
        _watchFocus = true;
    }

    private void OnRootPointer(InputEventKind kind, PointerRoutedEventArgs args)
    {
        if (args.Pointer.PointerId == _pointer?.PointerId)
            ProcessDragInput(new InputEventArgs(kind, args));
    }

    private void OnSessionLostFocus(object sender, RoutedEventArgs e)
    {
        if (Element.XamlRoot is { } root)
            for (var focused = FocusManager.GetFocusedElement(root) as DependencyObject;
                 focused != null; focused = VisualTreeHelper.GetParent(focused))
                if (ReferenceEquals(focused, Element))
                    return;
        OnInputReset();
    }

    private bool IsContextClick(InputEventArgs e)
    {
        if (!HasContextMenu || IsToggle || e.GetCurrentPoint(PositionElement) is not { } point ||
            point.Properties.PointerUpdateKind != PointerUpdateKind.RightButtonReleased)
            return false;
        double x = point.Position.X - _initialPosition.X, y = point.Position.Y - _initialPosition.Y;
        double threshold = NodifyEditor.MouseActionSuppressionThreshold;
        return x * x + y * y <= threshold * threshold;
    }

    protected virtual bool MatchesDragGesture(InputEventArgs e) => DragGesture.Matches(Element, e);
    protected virtual Point GetInitialPosition(InputEventArgs e) => e.GetCurrentPoint(PositionElement)?.Position ?? default;

    protected virtual bool CanCaptureInput(InputEventArgs e) =>
        e.PointerArgs is not { } args || args.Pointer.IsInContact || OwnsPointer(args.Pointer);

    protected virtual bool CaptureInput(InputEventArgs e) =>
        e.PointerArgs is not { } args || OwnsPointer(args.Pointer) || Element.CapturePointer(args.Pointer);

    private bool OwnsPointer(Pointer pointer)
    {
        if (Element.PointerCaptures is { } captures)
            foreach (var captured in captures)
                if (captured.PointerId == pointer.PointerId)
                    return true;
        return false;
    }

    protected virtual bool IsInputCaptureLost(InputEventArgs e) => e.Kind == InputEventKind.PointerCaptureLost;

    protected virtual bool IsInputEventPressed(InputEventArgs e) =>
        e.KeyArgs is { } key ? e.Kind == InputEventKind.KeyDown && !key.KeyStatus.WasKeyDown :
        e.GetCurrentPoint(PositionElement)?.Properties.PointerUpdateKind is
            PointerUpdateKind.LeftButtonPressed or PointerUpdateKind.MiddleButtonPressed or PointerUpdateKind.RightButtonPressed
            or PointerUpdateKind.XButton1Pressed or PointerUpdateKind.XButton2Pressed;

    protected virtual bool IsInputEventReleased(InputEventArgs e) =>
        e.Kind == InputEventKind.KeyUp || e.GetCurrentPoint(PositionElement)?.Properties.PointerUpdateKind is
            PointerUpdateKind.LeftButtonReleased or PointerUpdateKind.MiddleButtonReleased or PointerUpdateKind.RightButtonReleased
            or PointerUpdateKind.XButton1Released or PointerUpdateKind.XButton2Released;

    protected virtual void OnBegin(InputEventArgs e) { }
    protected virtual void OnEnd(InputEventArgs e) { }
    protected virtual void OnCancel(InputEventArgs e) { }
}

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;

namespace Nodify.Interactivity;

public abstract class InputElementState<TElement>(TElement element) : IInputHandler, IInputReset where TElement : FrameworkElement
{
    protected TElement Element { get; } = element;
    public bool RequiresInputCapture { get; protected set; }
    public bool ProcessHandledEvents { get; protected set; }

    protected virtual void OnPointerPressed(PointerRoutedEventArgs e) { }
    protected virtual void OnPointerReleased(PointerRoutedEventArgs e) { }
    protected virtual void OnPointerMoved(PointerRoutedEventArgs e) { }
    protected virtual void OnPointerWheelChanged(PointerRoutedEventArgs e) { }
    protected virtual void OnPointerCanceled(PointerRoutedEventArgs e) { }
    protected virtual void OnPointerCaptureLost(PointerRoutedEventArgs e) { }
    protected virtual void OnKeyDown(KeyRoutedEventArgs e) { }
    protected virtual void OnKeyUp(KeyRoutedEventArgs e) { }
    protected virtual void OnDoubleTapped(DoubleTappedRoutedEventArgs e) { }
    protected virtual void OnEvent(InputEventArgs e) { }
    protected virtual void OnInputReset() { }

    void IInputReset.ResetInput()
    {
        RequiresInputCapture = false;
        OnInputReset();
    }

    public virtual void HandleEvent(InputEventArgs e)
    {
        switch (e.Kind)
        {
            case InputEventKind.PointerPressed:
                OnPointerPressed(e.PointerArgs!);
                break;
            case InputEventKind.PointerReleased:
                OnPointerReleased(e.PointerArgs!);
                break;
            case InputEventKind.PointerMoved:
                OnPointerMoved(e.PointerArgs!);
                break;
            case InputEventKind.PointerWheelChanged:
                OnPointerWheelChanged(e.PointerArgs!);
                break;
            case InputEventKind.PointerCanceled:
                OnPointerCanceled(e.PointerArgs!);
                break;
            case InputEventKind.PointerCaptureLost:
                OnPointerCaptureLost(e.PointerArgs!);
                break;
            case InputEventKind.KeyDown:
                OnKeyDown(e.KeyArgs!);
                break;
            case InputEventKind.KeyUp:
                OnKeyUp(e.KeyArgs!);
                break;
            case InputEventKind.DoubleTapped:
                OnDoubleTapped(e.DoubleTapArgs!);
                break;
        }
        OnEvent(e);
    }
}

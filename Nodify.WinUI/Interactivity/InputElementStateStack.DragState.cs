using Microsoft.UI.Xaml;

namespace Nodify.Interactivity;

public partial class InputElementStateStack<TElement> where TElement : FrameworkElement
{
    /// <summary>A drag that can take over the native event currently being dispatched by the stack.</summary>
    public abstract class DragState(InputElementStateStack<TElement> stack) : DragState<TElement>(stack.Element), IInputElementState
    {
        public InputElementStateStack<TElement> Stack { get; } = stack;

        public virtual void Enter(IInputElementState? from)
        {
            if (Stack.CurrentInput is { } input &&
                input.Kind is InputEventKind.PointerPressed or InputEventKind.PointerMoved or InputEventKind.KeyDown)
                BeginDrag(input, dispatchInput: false);
        }

        public virtual void Exit() => ClearSession();
        public void PushState(IInputElementState newState) => Stack.PushState(newState);
        public void PopState() => Stack.PopState();
        protected override void OnCancel(InputEventArgs e) => PopState();
        protected override void OnEnd(InputEventArgs e) => PopState();
    }
}

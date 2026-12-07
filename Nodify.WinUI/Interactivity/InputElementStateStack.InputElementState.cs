using Microsoft.UI.Xaml;

namespace Nodify.Interactivity;

public partial class InputElementStateStack<TElement> where TElement : FrameworkElement
{
    public abstract class InputElementState(InputElementStateStack<TElement> stack)
        : InputElementState<TElement>(stack.Element), IInputElementState
    {
        protected InputElementStateStack<TElement> Stack { get; } = stack;
        public virtual void Enter(IInputElementState? from) { }
        public virtual void Exit() { }
        public void PushState(IInputElementState newState) => Stack.PushState(newState);
        public void PopState() => Stack.PopState();
    }
}

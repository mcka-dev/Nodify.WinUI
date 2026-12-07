using Microsoft.UI.Input;
using Microsoft.UI.Xaml.Input;
using Nodify.Interactivity;

namespace ContractClient;

internal sealed class ProbeDragStack : InputElementStateStack<InputProbeEditor>
{
    internal ProbeDragStack(InputProbeEditor editor) : base(editor) => PushState(new Idle(this));

    internal InputEventKind? StartKind { get; private set; }
    internal bool Completed { get; private set; }

    private sealed class Idle(ProbeDragStack stack) : InputElementState(stack)
    {
        protected override void OnPointerPressed(PointerRoutedEventArgs e) => PushState(new Active(stack));
    }

    private sealed class Active(ProbeDragStack stack) : DragState(stack)
    {
        protected override InputGesture DragGesture { get; } = new MouseGesture(PointerUpdateKind.LeftButtonPressed);
        protected override void OnBegin(InputEventArgs e) => stack.StartKind = e.Kind;

        protected override void OnEnd(InputEventArgs e)
        {
            stack.Completed = true;
            base.OnEnd(e);
        }
    }
}

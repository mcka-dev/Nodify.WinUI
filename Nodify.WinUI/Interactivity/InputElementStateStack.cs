using System.Collections.Generic;
using Microsoft.UI.Xaml;

namespace Nodify.Interactivity;

public partial class InputElementStateStack<TElement>(TElement element) : IInputHandler, IInputReset where TElement : FrameworkElement
{
    private readonly Stack<IInputElementState> _states = new();
    internal InputEventArgs? CurrentInput { get; private set; }
    protected TElement Element { get; } = element;

    public IInputElementState State => _states.Peek();
    public bool RequiresInputCapture => State.RequiresInputCapture;
    public bool ProcessHandledEvents => State.ProcessHandledEvents;

    public void PushState(IInputElementState newState)
    {
        _states.TryPeek(out var previous);
        _states.Push(newState);
        newState.Enter(previous);
    }

    public void PopState()
    {
        if (_states.Count <= 1)
            return;
        var previous = _states.Pop();
        previous.Exit();
        State.Enter(previous);
    }

    public void PopAllStates()
    {
        while (_states.Count > 1)
            PopState();
    }

    public void HandleEvent(InputEventArgs e)
    {
        var previous = CurrentInput;
        CurrentInput = e;
        try
        {
            State.HandleEvent(e);
            if (e.Kind is InputEventKind.PointerCaptureLost or InputEventKind.PointerCanceled &&
                State is not DragState { IsDragging: true })
                PopAllStates();
        }
        finally
        {
            CurrentInput = previous;
        }
    }

    public interface IInputElementState : IInputHandler
    {
        void Enter(IInputElementState? from);
        void Exit();
    }

    void IInputReset.ResetInput()
    {
        while (_states.Count > 1)
        {
            var state = State;
            (state as IInputReset)?.ResetInput();
            if (ReferenceEquals(state, State))
                PopState();
        }
        if (_states.TryPeek(out var initial))
            (initial as IInputReset)?.ResetInput();
    }
}

using System;
using System.Collections.Generic;

namespace Nodify.Interactivity;

/// <summary>Dispatches input to handlers in registration order.</summary>
public partial class InputProcessor
{
    private readonly List<IInputHandler> _handlers = new();

    public bool RequiresInputCapture { get; private set; }

    public void AddHandler(IInputHandler handler) =>
        _handlers.Add(handler ?? throw new ArgumentNullException(nameof(handler)));

    public void RemoveHandlers<T>() where T : IInputHandler
    {
        var removed = _handlers.FindAll(handler => handler.GetType() == typeof(T));
        _handlers.RemoveAll(handler => handler.GetType() == typeof(T));
        foreach (var handler in removed)
            (handler as IInputReset)?.ResetInput();
        RequiresInputCapture = _handlers.Exists(handler => handler.RequiresInputCapture);
    }

    public void Clear()
    {
        var removed = _handlers.ToArray();
        _handlers.Clear();
        foreach (var handler in removed)
            (handler as IInputReset)?.ResetInput();
        if (_owner != null && _owner.TryGetTarget(out var owner))
            owner.ReleasePointerCaptures();
        RequiresInputCapture = false;
    }

    internal void ResetHandlers()
    {
        foreach (var handler in _handlers.ToArray())
            (handler as IInputReset)?.ResetInput();
        RequiresInputCapture = false;
    }

    public void ProcessEvent(InputEventArgs e)
    {
        RequiresInputCapture = false;
        for (int i = 0; i < _handlers.Count; i++)
        {
            IInputHandler handler = _handlers[i];
            if (!e.Handled || handler.ProcessHandledEvents)
            {
                handler.HandleEvent(e);
                RequiresInputCapture |= handler.RequiresInputCapture;
            }
        }
    }
}

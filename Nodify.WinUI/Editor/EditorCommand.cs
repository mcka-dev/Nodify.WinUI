using System;
using System.Windows.Input;

namespace Nodify;

internal sealed class EditorCommand(Action<object?> execute, Func<bool> canExecute) : ICommand
{
    private bool _available = canExecute();
    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parameter) => canExecute();

    public void Execute(object? parameter)
    {
        if (canExecute())
            execute(parameter);
    }

    internal void Refresh()
    {
        bool available = canExecute();
        if (available == _available)
            return;
        _available = available;
        CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }
}

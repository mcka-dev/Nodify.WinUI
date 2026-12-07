using System.Windows.Input;

namespace Nodify.Wpf.ContractTests;

internal sealed class RecordingCommand(Func<object?, bool> canExecute, Action<object?> execute) : ICommand
{
    public bool CanExecute(object? parameter) => canExecute(parameter);
    public void Execute(object? parameter) => execute(parameter);
    public event EventHandler? CanExecuteChanged { add { } remove { } }
}

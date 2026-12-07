using System.Windows.Controls;
using System.Windows.Input;
using Nodify.Interactivity;

namespace Nodify.Wpf.ContractTests;

internal sealed class TraceInputState(string name, List<string> trace) : InputElementStateStack<Border>.IInputElementState
{
    public bool RequiresInputCapture { get; set; }
    public bool ProcessHandledEvents { get; init; }
    public bool Handle { get; init; }

    public void HandleEvent(InputEventArgs e)
    {
        trace.Add($"{name}/{e.RoutedEvent.Name}");
        if (Handle)
            e.Handled = true;
    }

    public void Enter(InputElementStateStack<Border>.IInputElementState? from) =>
        trace.Add($"{name}/enter/{from}");

    public void Exit() => trace.Add($"{name}/exit");
    public override string ToString() => name;
}

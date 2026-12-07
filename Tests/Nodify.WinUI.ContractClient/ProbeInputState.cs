using Nodify.Interactivity;

namespace ContractClient;

internal sealed class ProbeInputState(
    InputElementStateStack<InputProbeEditor> stack, string name, List<string> transitions)
    : InputElementStateStack<InputProbeEditor>.InputElementState(stack)
{
    internal string Name => name;
    public override void Enter(InputElementStateStack<InputProbeEditor>.IInputElementState? from) =>
        transitions.Add($"{name} from {(from as ProbeInputState)?.Name ?? "none"}");

    public override void Exit() => transitions.Add($"exit {name}");
}

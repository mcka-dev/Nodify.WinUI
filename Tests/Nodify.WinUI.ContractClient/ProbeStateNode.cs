using Nodify;
using Nodify.Interactivity;

namespace ContractClient;

public sealed partial class ProbeStateNode : StateNode
{
    public ProbeStateNode()
    {
        InputProcessor.AddHandler(new ProbeInputHandler(args =>
        {
            if (args.Kind == InputEventKind.PointerPressed)
                Presses++;
            if (args.Kind == InputEventKind.PointerReleased)
                Releases++;
        }, handledEventsToo: true));
    }

    internal int Presses { get; private set; }
    internal int Releases { get; private set; }

    internal bool Accepts(object source) => IsPointerGestureSource(source);
}

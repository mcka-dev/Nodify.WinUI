using Nodify.Playground;
using System.Windows.Input;

namespace Nodify.Wpf.ContractTests;

internal sealed class PlaygroundRetargetProbe(Connector connector) : RetargetConnections(connector)
{
    public bool CanRetarget => CanBegin;
    public void Begin() => OnBegin(new MouseEventArgs(Mouse.PrimaryDevice, 0));
    public void Move() => OnMouseMove(new MouseEventArgs(Mouse.PrimaryDevice, 0));
    public void End() => OnEnd(new MouseEventArgs(Mouse.PrimaryDevice, 0));
    public void Cancel() => OnCancel(new MouseEventArgs(Mouse.PrimaryDevice, 0));
}

using Microsoft.UI.Input;
using Nodify.Interactivity;

namespace Nodify.Shapes.Canvas;

public class LockedGestureMappings : UnboundGestureMappings
{
    public new static readonly LockedGestureMappings Instance = new();

    public LockedGestureMappings()
    {
        Editor.Pan.Value = new AnyGesture(new MouseGesture(PointerUpdateKind.LeftButtonPressed),
            new MouseGesture(PointerUpdateKind.RightButtonPressed), new MouseGesture(PointerUpdateKind.MiddleButtonPressed));
    }
}

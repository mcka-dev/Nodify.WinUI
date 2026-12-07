using Microsoft.UI.Input;
using Nodify.Interactivity;

namespace Nodify.Shapes.Canvas;

public class DrawingGesturesMappings : UnboundGestureMappings
{
    public new static readonly DrawingGesturesMappings Instance = new();
    public InputGestureRef Draw { get; } = new(new MouseGesture(PointerUpdateKind.LeftButtonPressed));
}

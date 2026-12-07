using Nodify.UndoRedo;

namespace Nodify.Shapes.Canvas;

public class EllipseViewModel : ShapeViewModel
{
    public EllipseViewModel() : this(ActionsHistory.Global) { }

    public EllipseViewModel(IActionsHistory history, string text = "Ellipse") : base(history, Colors[3], text) { }
}

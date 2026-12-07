using Nodify.UndoRedo;

namespace Nodify.Shapes.Canvas;

public class TriangleViewModel : ShapeViewModel
{
    public TriangleViewModel() : this(ActionsHistory.Global) { }

    public TriangleViewModel(IActionsHistory history, string text = "Triangle") : base(history, Colors[2], text) { }
}

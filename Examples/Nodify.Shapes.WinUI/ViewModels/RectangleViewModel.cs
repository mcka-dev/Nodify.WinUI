using Nodify.UndoRedo;

namespace Nodify.Shapes.Canvas;

public class RectangleViewModel : ShapeViewModel
{
    public RectangleViewModel() : this(ActionsHistory.Global) { }

    public RectangleViewModel(IActionsHistory history, string text = "Rectangle") : base(history, Colors[4], text) { }
}

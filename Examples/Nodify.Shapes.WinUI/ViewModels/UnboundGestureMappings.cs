using Nodify.Interactivity;

namespace Nodify.Shapes.Canvas;

public class UnboundGestureMappings : EditorGestures
{
    public static readonly UnboundGestureMappings Instance = new();

    public UnboundGestureMappings()
    {
        UnbindSelection(Editor.Selection);
        Editor.SelectAll.Unbind();
        Editor.Cutting.Unbind();
        Editor.PushItems.Unbind();
        UnbindSelection(ItemContainer.Selection);
        ItemContainer.Drag.Unbind();
        Connection.Unbind();
        Connector.Unbind();
        Editor.Keyboard.Unbind();
    }

    private static void UnbindSelection(SelectionGestures selection)
    {
        selection.Replace.Unbind();
        selection.Remove.Unbind();
        selection.Append.Unbind();
        selection.Invert.Unbind();
        selection.Cancel.Unbind();
    }
}

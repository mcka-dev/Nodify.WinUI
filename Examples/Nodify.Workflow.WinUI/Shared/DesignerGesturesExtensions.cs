using Nodify.Interactivity;

namespace Nodify.Workflow.Designer;

internal static class DesignerGesturesExtensions
{
    public static void LockEditing(this EditorGestures gestures)
    {
        // Make editor read-only by unbinding all gestures that would allow modifying the workflow

        gestures.Editor.Selection.Unbind();
        gestures.Editor.SelectAll.Unbind();
        gestures.Editor.Cutting.Unbind();
        gestures.Editor.PushItems.Unbind();

        gestures.Editor.Keyboard.ToggleSelected.Unbind();
        gestures.Editor.Keyboard.DragSelection.Unbind();
        gestures.Editor.Keyboard.DeselectAll.Unbind();

        gestures.ItemContainer.Selection.Unbind();
        gestures.ItemContainer.Drag.Unbind();

        gestures.Connection.Disconnect.Unbind();
        gestures.Connection.Split.Unbind();
        gestures.Connection.Selection.Unbind();

        gestures.Connector.Connect.Unbind();
        gestures.Connector.Disconnect.Unbind();

        gestures.Editor.Pan.Value = new AnyGesture(
            new Interactivity.MouseGesture(MouseAction.LeftButtonPressed),
            new Interactivity.MouseGesture(MouseAction.RightButtonPressed),
            new Interactivity.MouseGesture(MouseAction.MiddleButtonPressed));
    }

    private static void Unbind(this EditorGestures.SelectionGestures gestures)
    {
        gestures.Replace.Unbind();
        gestures.Remove.Unbind();
        gestures.Append.Unbind();
        gestures.Invert.Unbind();
        gestures.Select.Unbind();
    }
}

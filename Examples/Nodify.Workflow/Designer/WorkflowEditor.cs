using System.Windows.Input;
using Nodify.Interactivity;

namespace Nodify.Workflow.Designer;

public sealed class WorkflowEditor : NodifyEditor
{
    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        if (e.Handled)
            return;

        var local = ActualGestures.Editor;
        var defaults = EditorGestures.Mappings.Editor;
        e.Handled = Match(EditorCommands.ZoomIn, local.ZoomIn)
            || Match(EditorCommands.ZoomOut, local.ZoomOut)
            || Match(EditorCommands.BringIntoView, local.ResetViewport)
            || Match(EditorCommands.FitToScreen, local.FitToScreen)
            || Match(EditorCommands.SelectAll, local.SelectAll)
            || defaults.ZoomIn.Matches(this, e) || defaults.ZoomOut.Matches(this, e)
            || defaults.ResetViewport.Matches(this, e) || defaults.FitToScreen.Matches(this, e)
            || defaults.SelectAll.Matches(this, e);

        bool Match(RoutedCommand command, InputGestureRef gesture)
        {
            if (!gesture.Matches(this, e))
                return false;
            if (command.CanExecute(null, this))
                command.Execute(null, this);
            return true;
        }
    }
}

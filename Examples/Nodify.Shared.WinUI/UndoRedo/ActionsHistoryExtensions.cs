using System;

namespace Nodify.UndoRedo;

public static class ActionsHistoryExtensions
{
    public static void Record(this IActionsHistory history, Action execute, Action unexecute, string? label = null) =>
        history.Record(new DelegateAction(execute, unexecute, label));

    public static void ExecuteAction(this IActionsHistory history, IAction action)
    {
        action.Execute();
        history.Record(action);
    }
}

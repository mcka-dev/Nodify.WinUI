using System;

namespace Nodify;

/// <summary>A command whose owner explicitly raises changes to its execution conditions.</summary>
public sealed class RequeryCommand(Action execute, Func<bool>? canExecute = null)
    : DelegateCommand(execute, canExecute)
{
}

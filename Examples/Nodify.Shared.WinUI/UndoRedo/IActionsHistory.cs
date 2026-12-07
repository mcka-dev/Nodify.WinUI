using System;
using System.ComponentModel;

namespace Nodify.UndoRedo;

public interface IActionsHistory : INotifyPropertyChanged
{
    int MaxSize { get; set; }
    bool CanUndo { get; }
    bool CanRedo { get; }
    bool IsEnabled { get; set; }
    IAction? Current { get; }

    void Undo();
    void Redo();
    void Clear();
    void Record(IAction action);

    /// <summary>Merges recorded edits until the outer batch scope is disposed.</summary>
    IDisposable Batch(string? label = null);

    /// <summary>Merges recorded edits until history is resumed.</summary>
    void Pause(string? label = null);

    void Resume();
}

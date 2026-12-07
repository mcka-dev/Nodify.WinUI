using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace Nodify.UndoRedo;

/// <summary>Records edits and replays them on the thread that owns the edited model.</summary>
public class ActionsHistory : IActionsHistory
{
    private static readonly PropertyChangedEventArgs CanUndoChanged = new(nameof(CanUndo));
    private static readonly PropertyChangedEventArgs CanRedoChanged = new(nameof(CanRedo));
    private static readonly PropertyChangedEventArgs CurrentChanged = new(nameof(Current));
    private readonly List<IAction> _history = new();
    private readonly List<IAction> _batchHistory = new();
    private int _position = -1;
    private int _maxSize = 50;
    private int _batchDepth;
    private bool _isApplyingOperation;
    private string? _batchLabel;

    public event PropertyChangedEventHandler? PropertyChanged;
    public static readonly ActionsHistory Global = new();

    public bool IsBatching { get; private set; }

    public int MaxSize
    {
        get => _maxSize;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value);
            _maxSize = value;
        }
    }

    public bool CanRedo => _position < _history.Count - 1;
    public bool CanUndo => _position >= 0;
    public bool IsEnabled { get; set; } = true;
    public IAction? Current => CanUndo ? _history[_position] : null;

    public IDisposable Batch(string? label = null) => new BatchScope(this, label);

    public void Record(IAction action)
    {
        ArgumentNullException.ThrowIfNull(action);
        if (_isApplyingOperation || !IsEnabled)
            return;

        if (IsBatching)
            _batchHistory.Add(action);
        else
            AddToUndoStack(action);
    }

    public void Undo()
    {
        EnsureCanReplay(nameof(Undo));
        if (!CanUndo)
            return;

        var action = _history[_position];
        Replay(action.Undo, _position - 1);
    }

    public void Redo()
    {
        EnsureCanReplay(nameof(Redo));
        if (!CanRedo)
            return;

        int nextPosition = _position + 1;
        Replay(_history[nextPosition].Execute, nextPosition);
    }

    public void Clear()
    {
        EnsureNotApplying();
        _history.Clear();
        _batchHistory.Clear();
        _position = -1;
        NotifyHistoryChanged();
    }

    public void Pause(string? label = null)
    {
        EnsureNotApplying();
        if (_batchDepth > 0)
            return;

        _batchLabel = label;
        IsBatching = true;
    }

    public void Resume()
    {
        EnsureNotApplying();
        if (_batchDepth > 0)
            return;

        BatchAction? batch = _batchHistory.Count > 0 ? new BatchAction(_batchLabel, _batchHistory) : null;
        _batchHistory.Clear();
        _batchLabel = null;
        IsBatching = false;
        if (batch != null)
            AddToUndoStack(batch);
    }

    private void AddToUndoStack(IAction action)
    {
        int entriesToRetain = _position + 1;
        _history.RemoveRange(entriesToRetain, _history.Count - entriesToRetain);

        int excess = _history.Count - MaxSize + 1;
        if (excess > 0)
            _history.RemoveRange(0, excess);

        _history.Add(action);
        _position = _history.Count - 1;
        NotifyHistoryChanged();
    }

    private void Replay(Action apply, int newPosition)
    {
        _isApplyingOperation = true;
        try
        {
            apply();
            _position = newPosition;
        }
        finally
        {
            _isApplyingOperation = false;
        }
        NotifyHistoryChanged();
    }

    private void EnsureCanReplay(string operation)
    {
        EnsureNotApplying();
        if (IsBatching)
            throw new InvalidOperationException($"{operation} is not allowed during a batch.");
    }

    private void EnsureNotApplying()
    {
        if (_isApplyingOperation)
            throw new InvalidOperationException("The undo history is already replaying an edit.");
    }

    private void NotifyHistoryChanged()
    {
        PropertyChanged?.Invoke(this, CanUndoChanged);
        PropertyChanged?.Invoke(this, CanRedoChanged);
        PropertyChanged?.Invoke(this, CurrentChanged);
    }

    private sealed class BatchScope : IDisposable
    {
        private readonly ActionsHistory _history;
        private bool _disposed;

        public BatchScope(ActionsHistory history, string? label)
        {
            _history = history;
            _history.Pause(label);
            _history._batchDepth++;
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            _history._batchDepth--;
            _history.Resume();
        }
    }
}

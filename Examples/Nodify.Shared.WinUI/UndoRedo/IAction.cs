namespace Nodify.UndoRedo;

public interface IAction
{
    string? Label { get; }
    void Execute();
    void Undo();
}

namespace Nodify.Interactivity;

public interface IInputHandler
{
    void HandleEvent(InputEventArgs e);
    bool RequiresInputCapture { get; }
    bool ProcessHandledEvents { get; }
}

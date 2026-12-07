using Nodify.Interactivity;

namespace ContractClient;

internal class ProbeInputHandler(Action<InputEventArgs> handleEvent, bool handledEventsToo = false, bool capture = false)
    : IInputHandler
{
    public bool RequiresInputCapture => capture;
    public bool ProcessHandledEvents => handledEventsToo;
    public void HandleEvent(InputEventArgs e) => handleEvent(e);
}

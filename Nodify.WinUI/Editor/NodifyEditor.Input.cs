using Microsoft.UI.Xaml;
using Nodify.Interactivity;

namespace Nodify;

public partial class NodifyEditor
{
    protected InputProcessor InputProcessor { get; } = new();

    private void InitializeInput()
    {
        InitializeKeyboardNavigation();
        InitializeCommands();
        InputProcessor.AddSharedHandlers(this);
        InputProcessor.Attach(this);
        Unloaded += (_, _) => InputProcessor.ResetHandlers();
    }

    internal void ProcessInputEvent(InputEventArgs e)
    {
        UpdateInputLocation(e);
        InputProcessor.ProcessRoutedEvent(this, e);
    }

    internal void UpdateInputLocation(InputEventArgs e)
    {
        if (e.PointerArgs is { } pointer && e.Kind is not (InputEventKind.PointerCaptureLost or InputEventKind.PointerCanceled))
            MouseLocation = GetLocationInsideEditor(pointer);
    }

    internal void ResetPointerPan()
    {
        if (_panPointer != null)
            FinishPointerPan(true);
    }
}

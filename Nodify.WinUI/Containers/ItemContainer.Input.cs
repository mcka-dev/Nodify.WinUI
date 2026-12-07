using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Nodify.Interactivity;

namespace Nodify;

public partial class ItemContainer
{
    protected InputProcessor InputProcessor { get; } = new();

    private void InitializeInput()
    {
        InputProcessor.AddSharedHandlers(this);
        InputProcessor.Attach(this);
        Unloaded += (_, _) => InputProcessor.ResetHandlers();
    }

    internal void ProcessInputEvent(InputEventArgs e)
    {
        if (ItemsControl.ItemsControlFromItemContainer(this) is NodifyEditor editor)
            editor.UpdateInputLocation(e);
        InputProcessor.ProcessRoutedEvent(this, e);
    }

    internal void ResetInputGesture()
    {
        if (_pointerId.HasValue)
        {
            ClearDrag();
            ReleasePointerCaptures();
        }
    }
}

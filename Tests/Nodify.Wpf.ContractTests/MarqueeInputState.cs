using System.Windows.Input;
using Nodify.Interactivity;

namespace Nodify.Wpf.ContractTests;

internal sealed class MarqueeInputState(NodifyEditor editor) : EditorState.Selecting(editor)
{
    // Synthetic WPF key args consult the live keyboard device even when their routed
    // event is KeyDown. Supply the transitions without sending input to the user's desktop.
    protected override bool IsInputEventPressed(InputEventArgs e) => e.RoutedEvent == Keyboard.KeyDownEvent;
    protected override bool IsInputEventReleased(InputEventArgs e) => e.RoutedEvent == Keyboard.KeyUpEvent;
}

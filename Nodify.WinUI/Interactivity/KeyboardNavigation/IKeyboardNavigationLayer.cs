using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;

namespace Nodify.Interactivity;

/// <summary>Moves and restores focus within one collection of graph elements.</summary>
public interface IKeyboardNavigationLayer
{
    KeyboardNavigationLayerId Id { get; }
    IKeyboardFocusTarget<UIElement>? LastFocusedElement { get; }
    bool TryMoveFocus(FocusNavigationDirection direction);
    bool TryRestoreFocus();
    void OnActivated();
    void OnDeactivated();
}

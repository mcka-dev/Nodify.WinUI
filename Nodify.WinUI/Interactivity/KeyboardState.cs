using Microsoft.UI.Input;
using Windows.System;
using Windows.UI.Core;

namespace Nodify.Interactivity;

internal static class KeyboardState
{
    internal static bool IsDown(VirtualKey key) =>
        (InputKeyboardSource.GetKeyStateForCurrentThread(key) & CoreVirtualKeyStates.Down) != 0;

    internal static VirtualKeyModifiers Modifiers
    {
        get
        {
            var result = VirtualKeyModifiers.None;
            if (IsDown(VirtualKey.Control))
                result |= VirtualKeyModifiers.Control;
            if (IsDown(VirtualKey.Shift))
                result |= VirtualKeyModifiers.Shift;
            if (IsDown(VirtualKey.Menu))
                result |= VirtualKeyModifiers.Menu;
            if (IsDown(VirtualKey.LeftWindows) || IsDown(VirtualKey.RightWindows))
                result |= VirtualKeyModifiers.Windows;
            return result;
        }
    }
}

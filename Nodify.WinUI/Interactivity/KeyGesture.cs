using Microsoft.UI.Xaml;
using Windows.System;

namespace Nodify.Interactivity;

public class KeyGesture(VirtualKey key, VirtualKeyModifiers modifiers = VirtualKeyModifiers.None, string displayString = "") : InputGesture
{
    public VirtualKey Key { get; } = key;
    public VirtualKeyModifiers Modifiers { get; } = modifiers;
    public string DisplayString { get; } = displayString;

    public override bool Matches(UIElement targetElement, InputEventArgs inputEventArgs) =>
        inputEventArgs.KeyArgs is { } args && args.OriginalKey == Key && inputEventArgs.KeyModifiers == Modifiers;
}

using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Windows.System;

namespace Nodify.Interactivity;

/// <summary>Matches a native double tap with the configured pointer device and modifiers.</summary>
public sealed class DoubleTapGesture(PointerDeviceType? pointerDeviceType = PointerDeviceType.Mouse,
    VirtualKeyModifiers modifiers = VirtualKeyModifiers.None) : InputGesture
{
    public override bool Matches(UIElement targetElement, InputEventArgs inputEventArgs) =>
        inputEventArgs.DoubleTapArgs is { } tap && (pointerDeviceType == null || tap.PointerDeviceType == pointerDeviceType) &&
        inputEventArgs.KeyModifiers == modifiers;
}

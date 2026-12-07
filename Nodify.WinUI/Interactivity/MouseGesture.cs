using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Windows.System;

namespace Nodify.Interactivity;

/// <summary>Identifies a pointer button transition and the required modifier keys.</summary>
public sealed class MouseGesture(PointerUpdateKind Button, VirtualKeyModifiers Modifiers = VirtualKeyModifiers.None) : InputGesture
{
    public MouseGesture(PointerUpdateKind button, VirtualKeyModifiers modifiers, VirtualKey key) : this(button, modifiers) => Key = key;
    public MouseGesture(PointerUpdateKind button, VirtualKey key) : this(button, VirtualKeyModifiers.None, key) { }
    public MouseGesture(PointerUpdateKind button, VirtualKeyModifiers modifiers, bool ignoreModifierKeysOnRelease)
        : this(button, modifiers) => IgnoreModifierKeysOnRelease = ignoreModifierKeysOnRelease;

    public PointerUpdateKind Button { get; set; } = Button;
    public VirtualKeyModifiers Modifiers { get; set; } = Modifiers;
    public VirtualKey Key { get; set; }
    public bool IgnoreModifierKeysOnRelease { get; set; }

    public override bool Matches(UIElement targetElement, InputEventArgs inputEventArgs)
    {
        if (inputEventArgs.GetCurrentPoint(targetElement) is not { } point)
            return false;
        var transition = point.Properties.PointerUpdateKind;
        var release = ReleaseFor(Button);
        bool released = release != PointerUpdateKind.Other && transition == release;
        if (transition == PointerUpdateKind.Other || (transition != Button && !released))
            return false;
        return (Key == VirtualKey.None || KeyboardState.IsDown(Key)) &&
            (inputEventArgs.KeyModifiers == Modifiers ||
             (released && IgnoreModifierKeysOnRelease && inputEventArgs.KeyModifiers == VirtualKeyModifiers.None));
    }

    internal static PointerUpdateKind ReleaseFor(PointerUpdateKind button) => button switch
    {
        PointerUpdateKind.LeftButtonPressed => PointerUpdateKind.LeftButtonReleased,
        PointerUpdateKind.MiddleButtonPressed => PointerUpdateKind.MiddleButtonReleased,
        PointerUpdateKind.RightButtonPressed => PointerUpdateKind.RightButtonReleased,
        PointerUpdateKind.XButton1Pressed => PointerUpdateKind.XButton1Released,
        PointerUpdateKind.XButton2Pressed => PointerUpdateKind.XButton2Released,
        _ => PointerUpdateKind.Other
    };
}

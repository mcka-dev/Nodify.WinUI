using Microsoft.UI.Xaml;

namespace Nodify.Interactivity;

/// <summary>Allows a live editor to replace or unbind a gesture.</summary>
public sealed class InputGestureRef(InputGesture? value) : InputGesture
{
    public InputGesture? Value { get; set; } = value;

    public void Unbind() => Value = null;

    public override bool Matches(UIElement targetElement, InputEventArgs inputEventArgs) =>
        Value?.Matches(targetElement, inputEventArgs) == true;

    public static implicit operator InputGestureRef(MouseGesture gesture) => new(gesture);
    public static implicit operator InputGestureRef(KeyGesture gesture) => new(gesture);
    public static implicit operator InputGestureRef(MultiGesture gesture) => new(gesture);
}

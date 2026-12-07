namespace Nodify.Interactivity;

public static class InputGestureRefExtensions
{
    public static InputGestureRef AsRef(this InputGesture gesture) => new(gesture);
}

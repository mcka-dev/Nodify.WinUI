using Microsoft.UI.Xaml;

namespace Nodify.Interactivity;

public abstract class InputGesture
{
    public abstract bool Matches(UIElement targetElement, InputEventArgs inputEventArgs);
}

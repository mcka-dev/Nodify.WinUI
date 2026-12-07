using Microsoft.UI.Xaml;
using Windows.Foundation;

namespace Nodify.Interactivity;

public interface IKeyboardFocusTarget<out TElement> where TElement : UIElement
{
    Rect Bounds { get; }
    TElement Element { get; }
}

using System.Numerics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;

namespace Nodify.Interactivity;

public static partial class MinimapState
{
    public class KeyboardNavigation(Minimap minimap) : InputElementState<Minimap>(minimap)
    {
        protected override void OnKeyDown(KeyRoutedEventArgs e)
        {
            if (Element.FocusState == FocusState.Unfocused)
                return;

            var gestures = Element.ActualGestures;
            var input = new InputEventArgs(InputEventKind.KeyDown, e);
            if (gestures.Pan.TryGetNavigationDirection(Element, input, out var direction))
            {
                var step = (float)Minimap.NavigationStepSize;
                Element.UpdatePanning(new Vector2(-direction.X * step, direction.Y * step));
            }
            else if (gestures.ResetViewport.Matches(Element, input))
            {
                Element.ResetViewport();
            }
            else
            {
                return;
            }
            e.Handled = true;
        }
    }
}

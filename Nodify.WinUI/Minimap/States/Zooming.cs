using Microsoft.UI.Xaml.Input;

namespace Nodify.Interactivity;

public static partial class MinimapState
{
    public class Zooming(Minimap minimap) : InputElementState<Minimap>(minimap)
    {
        protected override void OnPointerWheelChanged(PointerRoutedEventArgs e)
        {
            if (Element.IsReadOnly || Element.ActualGestures.ZoomModifierKey != e.KeyModifiers)
                return;

            var delta = e.GetCurrentPoint(Element).Properties.MouseWheelDelta;
            Element.ZoomAtPosition(Minimap.WheelZoom(delta), Element.MouseLocation);
            e.Handled = true;
        }

        protected override void OnKeyDown(KeyRoutedEventArgs e)
        {
            if (Element.IsReadOnly)
                return;

            var gestures = Element.ActualGestures;
            var input = new InputEventArgs(InputEventKind.KeyDown, e);
            if (gestures.ZoomIn.Matches(Element, input))
                Element.ZoomIn();
            else if (gestures.ZoomOut.Matches(Element, input))
                Element.ZoomOut();
            else
                return;
            e.Handled = true;
        }
    }
}

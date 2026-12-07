using System;
using Microsoft.UI.Xaml.Input;
using Windows.Foundation;

namespace Nodify.Interactivity;

public static partial class EditorState
{
    public class PanningWithMouseWheel(NodifyEditor element) : InputElementState<NodifyEditor>(element)
    {
        protected override void OnPointerWheelChanged(PointerRoutedEventArgs e)
        {
            var gestures = Element.ActualGestures.Editor;
            bool horizontal = e.KeyModifiers == gestures.PanHorizontalModifierKey;
            if (gestures.PanWithMouseWheel && (horizontal || e.KeyModifiers == gestures.PanVerticalModifierKey))
            {
                double amount = Math.Sign(e.GetCurrentPoint(Element).Properties.MouseWheelDelta) * 60 / Element.ViewportZoom;
                Element.UpdatePanning(horizontal ? new Point(amount, 0) : new Point(0, amount));
                e.Handled = true;
            }
        }
    }
}

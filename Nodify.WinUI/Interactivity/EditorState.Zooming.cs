using System;
using Microsoft.UI.Xaml.Input;

namespace Nodify.Interactivity;

public static partial class EditorState
{
    public class Zooming(NodifyEditor element) : InputElementState<NodifyEditor>(element)
    {
        protected override void OnPointerWheelChanged(PointerRoutedEventArgs e)
        {
            if (!Element.DisableZooming && (AllowZoomingWhilePanning || !Element.IsPanning) &&
                (AllowZoomingWhileCutting || !Element.IsCutting) &&
                (AllowZoomingWhileSelecting || !Element.IsSelecting) &&
                (AllowZoomingWhilePushingItems || !Element.IsPushingItems) &&
                e.KeyModifiers == Element.ActualGestures.Editor.ZoomModifierKey)
            {
                int delta = e.GetCurrentPoint(Element).Properties.MouseWheelDelta;
                Element.ZoomAtPosition(Math.Pow(2, delta / 360d), Element.MouseLocation);
                e.Handled = true;
            }
        }
    }
}

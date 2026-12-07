using Microsoft.UI.Xaml.Input;

namespace Nodify.Interactivity;

public static partial class MinimapState
{
    public class Panning(Minimap minimap) : DragState<Minimap>(minimap)
    {
        protected override InputGesture DragGesture => Element.ActualGestures.DragViewport;
        protected override InputGesture CancelGesture => Element.ActualGestures.CancelAction;
        protected override bool CanBegin => !Element.IsReadOnly;
        protected override bool CanCancel => Minimap.AllowPanningCancellation;
        protected override bool IsToggle => EnableToggledPanningMode;

        protected override void OnBegin(InputEventArgs e)
        {
            if (e.PointerArgs is { } pointer)
                Element.TrackPointer(pointer);
            Element.BeginPanning();
            ProcessHandledEvents = true;
        }

        protected override void OnPointerMoved(PointerRoutedEventArgs e)
        {
            if (!IsDragging)
                return;
            Element.TrackPointer(e);
            Element.UpdatePanning(Element.MouseLocation);
            e.Handled = true;
        }

        protected override void OnEnd(InputEventArgs e)
        {
            ProcessHandledEvents = false;
            Element.EndPanning();
        }

        protected override void OnCancel(InputEventArgs e)
        {
            ProcessHandledEvents = false;
            Element.CancelPanning();
        }
    }
}

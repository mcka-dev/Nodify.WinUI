using Microsoft.UI.Xaml.Input;

namespace Nodify.Interactivity;

public static partial class EditorState
{
    public class Panning(NodifyEditor element) : InputElementState<NodifyEditor>(element)
    {
        protected override void OnPointerPressed(PointerRoutedEventArgs e) => Element.HandlePointerPressed(e);
        protected override void OnPointerReleased(PointerRoutedEventArgs e) => Element.HandlePointerReleased(e);
        protected override void OnPointerMoved(PointerRoutedEventArgs e) => Element.HandlePointerMoved(e);
        protected override void OnPointerCanceled(PointerRoutedEventArgs e) => Element.HandlePointerCanceled(e);
        protected override void OnPointerCaptureLost(PointerRoutedEventArgs e) => Element.HandlePointerCaptureLost(e);
        protected override void OnKeyUp(KeyRoutedEventArgs e) => Element.HandleKeyUp(e);
        protected override void OnInputReset() => Element.ResetPointerPan();
    }
}

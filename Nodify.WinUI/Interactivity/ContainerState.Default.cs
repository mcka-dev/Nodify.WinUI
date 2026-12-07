using Microsoft.UI.Xaml.Input;

namespace Nodify.Interactivity;

public static partial class ContainerState
{
    internal static void RegisterDefaultHandlers() =>
        InputProcessor.Shared<ItemContainer>.RegisterHandlerFactory(item => new Default(item));

    public sealed class Default : InputElementStateStack<ItemContainer>
    {
        public Default(ItemContainer element) : base(element) => PushState(new SelectingState(this));

        private sealed class SelectingState(Default stack) : InputElementState(stack)
        {
            protected override void OnPointerPressed(PointerRoutedEventArgs e) => Element.HandlePointerPressed(e);
            protected override void OnPointerReleased(PointerRoutedEventArgs e) => Element.HandlePointerReleased(e);
            protected override void OnPointerMoved(PointerRoutedEventArgs e) => Element.HandlePointerMoved(e);
            protected override void OnPointerCanceled(PointerRoutedEventArgs e) => Element.HandlePointerCanceled(e);
            protected override void OnPointerCaptureLost(PointerRoutedEventArgs e) => Element.HandlePointerCaptureLost(e);
            protected override void OnKeyUp(KeyRoutedEventArgs e) => Element.HandleKeyUp(e);
            protected override void OnKeyDown(KeyRoutedEventArgs e) => Element.HandleKeyDown(e);
            protected override void OnInputReset() => Element.ResetInputGesture();
        }
    }
}

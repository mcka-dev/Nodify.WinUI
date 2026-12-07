using Microsoft.UI.Xaml;

namespace Nodify.Interactivity;

public static class InputProcessorExtensions
{
    public static void AddSharedHandlers<TElement>(this InputProcessor processor, TElement element)
        where TElement : FrameworkElement => processor.AddHandler(new InputProcessor.Shared<TElement>(element));
}

using Windows.Foundation;

namespace Nodify.Events;

/// <summary>Provides the sizes associated with a grouping node resize event.</summary>
public class ResizeEventArgs(Size previousSize, Size newSize) : EditorRoutedEventArgs
{
    public Size PreviousSize { get; } = previousSize;
    public Size NewSize { get; } = newSize;
    public GroupingNode? OriginalSource { get; internal init; }
    public GroupingNode? Source => OriginalSource;
}

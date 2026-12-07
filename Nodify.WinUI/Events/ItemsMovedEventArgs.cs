using System.Collections.Generic;
using Windows.Foundation;

namespace Nodify.Events;

public sealed class ItemsMovedEventArgs : EditorRoutedEventArgs
{
    internal ItemsMovedEventArgs(NodifyEditor source, IReadOnlyCollection<object?> items, Point offset)
    {
        OriginalSource = source;
        Items = items;
        Offset = offset;
    }

    public NodifyEditor OriginalSource { get; }
    public NodifyEditor Source => OriginalSource;
    public IReadOnlyCollection<object?> Items { get; }
    public Point Offset { get; set; }
}

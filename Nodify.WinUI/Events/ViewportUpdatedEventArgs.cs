namespace Nodify.Events;

public sealed class ViewportUpdatedEventArgs : EditorRoutedEventArgs
{
    internal ViewportUpdatedEventArgs(NodifyEditor source) => OriginalSource = source;
    public NodifyEditor OriginalSource { get; }
    public NodifyEditor Source => OriginalSource;
}

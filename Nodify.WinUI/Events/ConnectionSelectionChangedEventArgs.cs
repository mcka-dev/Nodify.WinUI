namespace Nodify.Events;

public sealed class ConnectionSelectionChangedEventArgs(ConnectionContainer source, bool isSelected) : EditorRoutedEventArgs
{
    public ConnectionContainer OriginalSource { get; } = source;
    public bool IsSelected { get; } = isSelected;
}

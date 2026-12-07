using Windows.Foundation;

namespace Nodify.Events;

/// <summary>Provides the model and graph coordinates for a connection action.</summary>
public class ConnectionEventArgs(object? connection) : EditorRoutedEventArgs
{
    public object? Connection { get; } = connection;
    public Point SplitLocation { get; set; }
    public BaseConnection? OriginalSource { get; internal init; }
    public BaseConnection? Source => OriginalSource;
}

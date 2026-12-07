using Windows.Foundation;

namespace Nodify.Events;

/// <summary>Describes a request to disconnect a graph port.</summary>
public class ConnectorEventArgs(object? connector) : EditorRoutedEventArgs
{
    public Point Anchor { get; set; }
    public object? Connector { get; } = connector;
    public Connector? OriginalSource { get; internal init; }
    public Connector? Source => OriginalSource;
}

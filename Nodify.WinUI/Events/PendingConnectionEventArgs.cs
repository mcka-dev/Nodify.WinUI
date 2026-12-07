using Windows.Foundation;

namespace Nodify.Events;

/// <summary>Describes the source, target and graph coordinates of a pending connection.</summary>
public class PendingConnectionEventArgs(object? sourceConnector) : EditorRoutedEventArgs
{
    public Point Anchor { get; set; }
    public object? SourceConnector { get; } = sourceConnector;
    public object? TargetConnector { get; set; }
    public double OffsetX { get; set; }
    public double OffsetY { get; set; }
    public bool Canceled { get; set; }
    public Connector? OriginalSource { get; internal init; }
    public Connector? Source => OriginalSource;
    internal bool IsKeyboardInitiated { get; init; }
}

using Windows.Foundation;

namespace Nodify.Events;

/// <summary>Requests a relative zoom around a point in the editor's graph space.</summary>
public class ZoomEventArgs(double zoom, Point location) : EditorRoutedEventArgs
{
    public double Zoom { get; } = zoom;
    public Point Location { get; } = location;
    public Minimap? OriginalSource { get; internal init; }
    public Minimap? Source => OriginalSource;
}

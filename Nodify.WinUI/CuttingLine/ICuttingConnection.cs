using Windows.Foundation;

namespace Nodify;

/// <summary>Provides intersection testing for a registered custom connection whose visible geometry is drawn outside XAML Shapes.</summary>
public interface ICuttingConnection
{
    /// <summary>Tests the cut segment in the connection element's local coordinate space.</summary>
    bool IntersectsCut(Point start, Point end);
}

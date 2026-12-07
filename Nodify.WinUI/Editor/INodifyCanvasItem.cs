using Windows.Foundation;

namespace Nodify;

public interface INodifyCanvasItem
{
    Point Location { get; }
    Size DesiredSize { get; }
    void Arrange(Rect rect);
}

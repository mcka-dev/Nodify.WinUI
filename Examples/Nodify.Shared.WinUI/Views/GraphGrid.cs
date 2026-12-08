using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using GridPath = Microsoft.UI.Xaml.Shapes.Path;

namespace Nodify.Samples.WinUI;

public sealed class GraphGrid
{
    private readonly RectangleGeometry _clip = new();
    private readonly GraphGridLines _fine;
    private readonly GraphGridLines _coarse;
    private Size _size;

    public GraphGrid(UIElement layer, GridPath fine, GridPath coarse)
    {
        layer.Clip = _clip;
        _fine = new GraphGridLines(fine);
        _coarse = new GraphGridLines(coarse);
    }

    public void Update(Point location, Size size, double zoom, uint gridSpacing)
    {
        if (!(size.Width > 0 && size.Height > 0 && double.IsFinite(size.Width) && double.IsFinite(size.Height)))
            return;

        if (_size != size)
        {
            _size = size;
            _clip.Rect = new Rect(0, 0, size.Width, size.Height);
        }

        double spacing = gridSpacing * zoom;
        double x = location.X * zoom;
        double y = location.Y * zoom;
        _fine.Update(size, spacing, x, y);
        _coarse.Update(size, spacing * 10, x, y);
    }
}

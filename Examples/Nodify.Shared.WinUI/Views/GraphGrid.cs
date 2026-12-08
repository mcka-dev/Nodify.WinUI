using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using GridPath = Microsoft.UI.Xaml.Shapes.Path;

namespace Nodify.Samples.WinUI;

public sealed class GraphGrid
{
    private readonly Grid _layer;
    private readonly GridPath _fine;
    private readonly GridPath _coarse;
    private readonly TranslateTransform _fineOffset = new();
    private readonly TranslateTransform _coarseOffset = new();
    private double _width;
    private double _height;
    private double _spacing;

    public GraphGrid(Grid layer, GridPath fine, GridPath coarse)
    {
        _layer = layer;
        _fine = fine;
        _coarse = coarse;
        _fine.RenderTransform = _fineOffset;
        _coarse.RenderTransform = _coarseOffset;
    }

    public void Update(Point location, Size size, double zoom, uint gridSpacing)
    {
        if (size.Width <= 0 || size.Height <= 0)
            return;

        double spacing = gridSpacing * zoom;
        if (_width != size.Width || _height != size.Height || _spacing != spacing)
        {
            _width = size.Width;
            _height = size.Height;
            _spacing = spacing;
            _layer.Clip = new RectangleGeometry { Rect = new Rect(0, 0, _width, _height) };

            // Assign the complete geometry so WinUI invalidates the path on the first frame.
            _fine.Data = CreateGeometry(spacing);
            _coarse.Data = CreateGeometry(spacing * 10);
        }

        Place(_fineOffset, location, zoom, spacing);
        Place(_coarseOffset, location, zoom, spacing * 10);
    }

    private GeometryGroup CreateGeometry(double step)
    {
        var geometry = new GeometryGroup();
        if (step < 6)
            return geometry;

        for (double x = 0; x <= _width + step; x += step)
            geometry.Children.Add(new LineGeometry { StartPoint = new Point(x, 0), EndPoint = new Point(x, _height + step) });
        for (double y = 0; y <= _height + step; y += step)
            geometry.Children.Add(new LineGeometry { StartPoint = new Point(0, y), EndPoint = new Point(_width + step, y) });

        return geometry;
    }

    private static void Place(TranslateTransform translation, Point location, double zoom, double step)
    {
        if (step < 6)
            return;

        translation.X = -((location.X * zoom % step + step) % step);
        translation.Y = -((location.Y * zoom % step + step) % step);
    }
}

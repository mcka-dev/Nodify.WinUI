using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using GridPath = Microsoft.UI.Xaml.Shapes.Path;

namespace Nodify.Playground.WinUI;

internal sealed class PlaygroundGrid
{
    private readonly Grid _layer;
    private readonly GeometryGroup _fine = new() { Transform = new TranslateTransform() };
    private readonly GeometryGroup _coarse = new() { Transform = new TranslateTransform() };
    private double _width;
    private double _height;
    private double _spacing;

    internal PlaygroundGrid(Grid layer, GridPath fine, GridPath coarse)
    {
        _layer = layer;
        fine.Data = _fine;
        coarse.Data = _coarse;
    }

    internal void Update(Point location, Size size, double zoom, uint gridSpacing)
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

            // Subpixel grid lines are only visible at a coarser scale. Keep their model spacing unchanged.
            Rebuild(_fine, spacing >= 6 ? spacing : 0);
            Rebuild(_coarse, spacing * 10 >= 6 ? spacing * 10 : 0);
        }

        Place(_fine, location, zoom, spacing);
        Place(_coarse, location, zoom, spacing * 10);
    }

    private void Rebuild(GeometryGroup geometry, double step)
    {
        geometry.Children.Clear();
        if (step <= 0)
            return;

        for (double x = 0; x <= _width + step; x += step)
            geometry.Children.Add(new LineGeometry { StartPoint = new Point(x, 0), EndPoint = new Point(x, _height + step) });
        for (double y = 0; y <= _height + step; y += step)
            geometry.Children.Add(new LineGeometry { StartPoint = new Point(0, y), EndPoint = new Point(_width + step, y) });
    }

    private static void Place(GeometryGroup geometry, Point location, double zoom, double step)
    {
        if (geometry.Children.Count == 0)
            return;

        var translation = (TranslateTransform)geometry.Transform;
        translation.X = -((location.X * zoom % step + step) % step);
        translation.Y = -((location.Y * zoom % step + step) % step);
    }
}

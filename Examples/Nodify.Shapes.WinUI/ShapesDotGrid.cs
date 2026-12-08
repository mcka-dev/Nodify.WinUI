using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using GridPath = Microsoft.UI.Xaml.Shapes.Path;

namespace Nodify.Shapes.WinUI;

internal sealed class ShapesDotGrid
{
    private const double Spacing = 30;
    private readonly GridPath _path;
    private readonly CompositeTransform _transform = new();
    private readonly RectangleGeometry _clip = new();
    private Size _size;
    private double _width;
    private int _rows;

    public ShapesDotGrid(UIElement layer, GridPath path)
    {
        _path = path;
        _path.RenderTransform = _transform;
        layer.Clip = _clip;
    }

    public void Update(Point location, Size size, double zoom)
    {
        if (!(size.Width > 0 && size.Height > 0 && zoom > 0))
            return;

        if (_size != size)
        {
            _size = size;
            _clip.Rect = new Rect(0, 0, size.Width, size.Height);
        }

        double width = size.Width / zoom + Spacing;
        int rows = (int)Math.Ceiling(size.Height / (zoom * Spacing)) + 1;
        if (width > _width || rows > _rows)
        {
            _width = Math.Max(_width, Math.Ceiling(width / Spacing) * Spacing);
            _rows = Math.Max(_rows, rows);
            // Each dashed line draws a row of 1×1 dots.
            var geometry = new GeometryGroup();
            for (int row = 0; row < _rows; row++)
            {
                double y = row * Spacing + 0.5;
                geometry.Children.Add(new LineGeometry { StartPoint = new Point(0, y), EndPoint = new Point(_width, y) });
            }
            _path.Data = geometry;
        }

        double x = Phase(location.X);
        double yOffset = Phase(location.Y);
        if (_transform.ScaleX != zoom)
        {
            _transform.ScaleX = zoom;
            _transform.ScaleY = zoom;
        }
        if (_transform.TranslateX != x * zoom)
            _transform.TranslateX = x * zoom;
        if (_transform.TranslateY != yOffset * zoom)
            _transform.TranslateY = yOffset * zoom;
    }

    private static double Phase(double location)
    {
        double offset = -(location % Spacing);
        return offset > 0 ? offset - Spacing : offset;
    }
}

using System;
using System.Numerics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using GridPath = Microsoft.UI.Xaml.Shapes.Path;

namespace Nodify.Samples.WinUI;

internal sealed class GraphGridLines
{
    private const double MinimumSpacing = 6;

    private readonly GridPath _path;
    private readonly double _strokeThickness;
    private readonly CompositeTransform _transform = new();
    private int _columns;
    private int _rows;
    private double _spacing;
    private double _offsetX;
    private double _offsetY;
    private bool _visible = true;

    public GraphGridLines(GridPath path)
    {
        _path = path;
        _strokeThickness = path.StrokeThickness;
        _path.RenderTransform = _transform;
    }

    public void Update(Size size, double spacing, double x, double y)
    {
        bool visible = spacing >= MinimumSpacing && double.IsFinite(spacing);
        if (_visible != visible)
        {
            _visible = visible;
            _path.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
        }
        if (!visible)
            return;

        EnsureCapacity(size, spacing);

        double offsetX = Offset(x, spacing);
        double offsetY = Offset(y, spacing);
        // Preserve the stroke width while scaling the unit-spaced geometry.
        if (_spacing != spacing)
        {
            _spacing = spacing;
            _path.StrokeThickness = _strokeThickness / spacing;
            _transform.ScaleX = spacing;
            _transform.ScaleY = spacing;
        }
        if (_offsetX != offsetX)
        {
            _offsetX = offsetX;
            _transform.TranslateX = offsetX;
        }
        if (_offsetY != offsetY)
        {
            _offsetY = offsetY;
            _transform.TranslateY = offsetY;
        }
    }

    private void EnsureCapacity(Size size, double spacing)
    {
        if (size.Width <= (_columns - 1) * spacing && size.Height <= (_rows - 1) * spacing)
            return;

        int columns = (int)Math.Ceiling(size.Width / spacing) + 1;
        int rows = (int)Math.Ceiling(size.Height / spacing) + 1;
        _columns = Math.Max(_columns, (int)BitOperations.RoundUpToPowerOf2((uint)columns));
        _rows = Math.Max(_rows, (int)BitOperations.RoundUpToPowerOf2((uint)rows));

        var geometry = new GeometryGroup();
        for (int x = 0; x <= _columns; x++)
            geometry.Children.Add(new LineGeometry { StartPoint = new Point(x, 0), EndPoint = new Point(x, _rows) });
        for (int y = 0; y <= _rows; y++)
            geometry.Children.Add(new LineGeometry { StartPoint = new Point(0, y), EndPoint = new Point(_columns, y) });

        _path.Data = geometry;
    }

    private static double Offset(double coordinate, double spacing)
    {
        double offset = -(coordinate % spacing);
        return offset > 0 ? offset - spacing : offset;
    }
}

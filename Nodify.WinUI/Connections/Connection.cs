using System;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;

namespace Nodify;

/// <summary>Draws a cubic graph connection between two anchors.</summary>
public partial class Connection : BaseConnection
{
    public Connection() => DefaultStyleKey = typeof(Connection);

    protected override PathGeometry DrawLineGeometry(Point source, Point target)
    {
        var (p0, p1, p2, p3) = GetBezierControlPoints(source, target);
        var figure = new PathFigure { StartPoint = source, IsFilled = false };
        figure.Segments.Add(new LineSegment { Point = p0 });
        figure.Segments.Add(new BezierSegment { Point1 = p1, Point2 = p2, Point3 = p3 });
        figure.Segments.Add(new LineSegment { Point = target });
        return CreatePath(figure);
    }

    protected override void DrawDirectionalArrowsGeometry(PathGeometry geometry, Point source, Point target)
    {
        var (p0, p1, p2, p3) = GetBezierControlPoints(source, target);
        uint count = DirectionalArrowsCount;
        for (uint i = 0; i < count; i++)
        {
            double t = GetDirectionalArrowPhase(i);
            double u = 1 - t;
            var direction = new Point(
                3 * (p0.X - p1.X) * u * u + 6 * (p1.X - p2.X) * u * t + 3 * (p2.X - p3.X) * t * t,
                3 * (p0.Y - p1.Y) * u * u + 6 * (p1.Y - p2.Y) * u * t + 3 * (p2.Y - p3.Y) * t * t);
            DrawDirectionalArrowheadGeometry(geometry, direction, InterpolateCubicBezier(p0, p1, p2, p3, t));
        }
    }

    protected override Point GetTextCenter(Point source, Point target)
    {
        var (p0, p1, p2, p3) = GetBezierControlPoints(source, target);
        return InterpolateCubicBezier(p0, p1, p2, p3, 0.5);
    }

    private (Point P0, Point P1, Point P2, Point P3) GetBezierControlPoints(Point source, Point target)
    {
        double width = Math.Abs(target.X - source.X);
        double height = Math.Abs(target.Y - source.Y);
        double offset = Math.Max(Math.Min(100, height), width / 2);
        offset = Math.Min(100 + Math.Sqrt(width * 25), offset) * DirectionSign;
        if (TargetOrientation != SourceOrientation)
            offset *= 0.5;

        var (start, end) = GetSpacingPoints(source, target);
        return (start, Offset(start, offset, 0, SourceOrientation), Offset(end, -offset, 0, TargetOrientation), end);
    }

    protected static Point InterpolateCubicBezier(Point p0, Point p1, Point p2, Point p3, double t)
    {
        double u = 1 - t;
        double a = u * u * u;
        double b = 3 * t * u * u;
        double c = 3 * t * t * u;
        double d = t * t * t;
        return new Point(a * p0.X + b * p1.X + c * p2.X + d * p3.X, a * p0.Y + b * p1.Y + c * p2.Y + d * p3.Y);
    }
}

using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;

namespace Nodify;

/// <summary>Draws a line with optional rounded transitions to the connectors.</summary>
public partial class LineConnection : BaseConnection
{
    public new static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register(
        nameof(CornerRadius), typeof(double), typeof(LineConnection), new PropertyMetadata(5d, (sender, _) =>
            ((LineConnection)sender).InvalidateConnectionGeometry()));

    public LineConnection() => DefaultStyleKey = typeof(LineConnection);

    public new double CornerRadius
    {
        get => (double)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    protected override PathGeometry DrawLineGeometry(Point source, Point target)
    {
        var (start, end) = GetSpacingPoints(source, target);
        var figure = new PathFigure { StartPoint = source, IsFilled = false };
        if (CornerRadius > 0 && Spacing > 0)
        {
            AddSmoothCorner(figure, source, start, end, CornerRadius);
            AddSmoothCorner(figure, start, end, target, CornerRadius);
        }
        else
        {
            figure.Segments.Add(new LineSegment { Point = start });
            figure.Segments.Add(new LineSegment { Point = end });
        }
        figure.Segments.Add(new LineSegment { Point = target });
        return CreatePath(figure);
    }

    protected override void DrawDefaultArrowhead(PathGeometry geometry, Point source, Point target,
        ConnectionDirection arrowDirection = ConnectionDirection.Forward, Orientation orientation = Orientation.Horizontal)
    {
        if (Spacing >= 1)
        {
            base.DrawDefaultArrowhead(geometry, source, target, arrowDirection, orientation);
            return;
        }

        double angle = Math.Atan2(source.Y - target.Y, source.X - target.X);
        (double sin, double cos) = Math.SinCos(angle);
        var size = ArrowSize;
        double x = size.Width * cos;
        double y = size.Width * sin;
        double crossX = size.Height * sin / 2;
        double crossY = size.Height * cos / 2;
        AddPolygon(geometry, target, new Point(target.X + x - crossX, target.Y + y + crossY),
            new Point(target.X + x + crossX, target.Y + y - crossY));
    }

    protected override void DrawDirectionalArrowsGeometry(PathGeometry geometry, Point source, Point target)
    {
        var (start, end) = GetSpacingPoints(source, target);
        var direction = new Point(start.X - end.X, start.Y - end.Y);
        uint count = DirectionalArrowsCount;
        for (uint i = 0; i < count; i++)
            DrawDirectionalArrowheadGeometry(geometry, direction, InterpolateLineSegment(start, end, GetDirectionalArrowPhase(i)));
    }

    protected static Point InterpolateLineSegment(Point start, Point end, double t) =>
        new(start.X + (end.X - start.X) * t, start.Y + (end.Y - start.Y) * t);

    protected static ((Point SegmentStart, Point SegmentEnd), Point InterpolatedPoint) InterpolateLine(
        Point p0, Point p1, Point p2, double t) => InterpolatePolyline(stackalloc Point[] { p0, p1, p2 }, t);

    protected static ((Point SegmentStart, Point SegmentEnd), Point InterpolatedPoint) InterpolateLine(
        Point p0, Point p1, Point p2, Point p3, double t) => InterpolatePolyline(stackalloc Point[] { p0, p1, p2, p3 }, t);

    private static ((Point SegmentStart, Point SegmentEnd), Point InterpolatedPoint) InterpolatePolyline(
        ReadOnlySpan<Point> points, double t)
    {
        Span<double> lengths = stackalloc double[points.Length - 1];
        double length = 0;
        for (int i = 0; i < lengths.Length; i++)
        {
            lengths[i] = Math.Sqrt(DistanceSquared(points[i], points[i + 1]));
            length += lengths[i];
        }

        double distance = length * t;
        for (int i = 0; i < lengths.Length; i++)
        {
            if (lengths[i] > 0 && distance <= lengths[i])
                return ((points[i], points[i + 1]), InterpolateLineSegment(points[i], points[i + 1], distance / lengths[i]));
            distance -= lengths[i];
        }

        return ((points[^1], points[^1]), points[^1]);
    }

    protected static double DistanceSquared(Point first, Point second)
    {
        double x = (double)second.X - first.X;
        double y = (double)second.Y - first.Y;
        return x * x + y * y;
    }

    protected static void AddSmoothCorner(PathFigure figure, Point start, Point corner, Point end, double radius)
    {
        double distanceToCorner = Math.Sqrt(DistanceSquared(start, corner));
        double distanceFromCorner = Math.Sqrt(DistanceSquared(corner, end));
        radius = Math.Min(Math.Min(distanceToCorner, distanceFromCorner) / 2, radius);
        var from = distanceToCorner == 0 ? corner : InterpolateLineSegment(corner, start, radius / distanceToCorner);
        var to = distanceFromCorner == 0 ? corner : InterpolateLineSegment(corner, end, radius / distanceFromCorner);
        figure.Segments.Add(new LineSegment { Point = from });
        figure.Segments.Add(new QuadraticBezierSegment { Point1 = corner, Point2 = to });
    }
}

using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;

namespace Nodify;

/// <summary>Draws a connection whose center section is controlled by an angle.</summary>
public partial class CircuitConnection : LineConnection
{
    protected const double Degrees = Math.PI / 180d;

    public static readonly DependencyProperty AngleProperty = DependencyProperty.Register(
        nameof(Angle), typeof(double), typeof(CircuitConnection), new PropertyMetadata(45d, (sender, _) =>
            ((CircuitConnection)sender).InvalidateConnectionGeometry()));

    public CircuitConnection() => DefaultStyleKey = typeof(CircuitConnection);

    public double Angle
    {
        get => (double)GetValue(AngleProperty);
        set => SetValue(AngleProperty, value);
    }

    protected override PathGeometry DrawLineGeometry(Point source, Point target)
    {
        var (p0, p1, p2) = GetLinePoints(source, target);
        var figure = new PathFigure { StartPoint = source, IsFilled = false };
        if (CornerRadius > 0)
        {
            AddSmoothCorner(figure, source, p0, p1, CornerRadius);
            AddSmoothCorner(figure, p0, p1, p2, CornerRadius);
            AddSmoothCorner(figure, p1, p2, target, CornerRadius);
        }
        else
        {
            figure.Segments.Add(new LineSegment { Point = p0 });
            figure.Segments.Add(new LineSegment { Point = p1 });
            figure.Segments.Add(new LineSegment { Point = p2 });
        }
        figure.Segments.Add(new LineSegment { Point = target });
        return CreatePath(figure);
    }

    protected override (Point Start, Point End) GetArrowOrigins(Point source, Point target)
    {
        var (p0, p1, _) = GetLinePoints(source, target);
        return Spacing < 1 ? (p1, p1) : (p0, p1);
    }

    protected override Point GetTextCenter(Point source, Point target)
    {
        var (p0, p1, p2) = GetLinePoints(source, target);
        return DistanceSquared(p0, p1) > DistanceSquared(p1, p2)
            ? InterpolateLineSegment(p0, p1, 0.5)
            : InterpolateLineSegment(p1, p2, 0.5);
    }

    protected override void DrawDirectionalArrowsGeometry(PathGeometry geometry, Point source, Point target)
    {
        var (p0, p1, p2) = GetLinePoints(source, target);
        uint count = DirectionalArrowsCount;
        for (uint i = 0; i < count; i++)
        {
            var ((start, end), point) = InterpolateLine(p0, p1, p2, GetDirectionalArrowPhase(i));
            DrawDirectionalArrowheadGeometry(geometry, new Point(start.X - end.X, start.Y - end.Y), point);
        }
    }

    private (Point Start, Point Corner, Point End) GetLinePoints(Point source, Point target)
    {
        if (Spacing > 0)
            target = Offset(target, -ArrowSize.Width * DirectionSign, 0, TargetOrientation);

        var (start, end) = GetSpacingPoints(source, target);
        return (start, GetControlPoint(start, end), end);
    }

    private Point GetControlPoint(Point source, Point target)
    {
        double deltaX = (double)target.X - source.X;
        double deltaY = (double)target.Y - source.Y;
        double tangent = Math.Tan(Angle * Degrees);
        double width = Math.Abs(deltaX);
        double height = Math.Abs(deltaY);
        double slopeWidth = height / tangent;
        if (width > slopeWidth)
            return deltaX > 0 ? new Point(target.X - slopeWidth, source.Y) : new Point(source.X - slopeWidth, target.Y);

        double slopeHeight = width * tangent;
        if (height > slopeHeight)
        {
            if (deltaY > 0)
                return deltaX < 0 ? new Point(source.X, target.Y - slopeHeight) : new Point(target.X, source.Y + slopeHeight);

            if (deltaX < 0)
                return new Point(source.X, target.Y + slopeHeight);
        }

        return new Point(target.X, source.Y - slopeHeight);
    }
}

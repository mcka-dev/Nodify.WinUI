using System;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;

namespace Nodify;

internal static class PathGeometryCopy
{
    internal static PathGeometry Create(PathGeometry source)
    {
        var result = new PathGeometry { FillRule = source.FillRule };
        if (source.Transform is { } transform)
        {
            var origin = transform.TransformPoint(default);
            var x = transform.TransformPoint(new Point(1, 0));
            var y = transform.TransformPoint(new Point(0, 1));
            result.Transform = new MatrixTransform
            {
                Matrix = new Matrix(x.X - origin.X, x.Y - origin.Y, y.X - origin.X, y.Y - origin.Y, origin.X, origin.Y)
            };
        }
        foreach (var figure in source.Figures)
            result.Figures.Add(CopyFigure(figure));
        return result;
    }

    private static PathFigure CopyFigure(PathFigure figure)
    {
        var copy = new PathFigure { StartPoint = figure.StartPoint, IsClosed = figure.IsClosed, IsFilled = figure.IsFilled };
        foreach (var segment in figure.Segments)
        {
            copy.Segments.Add(segment switch
            {
                LineSegment line => new LineSegment { Point = line.Point },
                BezierSegment curve => new BezierSegment { Point1 = curve.Point1, Point2 = curve.Point2, Point3 = curve.Point3 },
                QuadraticBezierSegment curve => new QuadraticBezierSegment { Point1 = curve.Point1, Point2 = curve.Point2 },
                ArcSegment arc => new ArcSegment
                {
                    Point = arc.Point,
                    Size = arc.Size,
                    RotationAngle = arc.RotationAngle,
                    IsLargeArc = arc.IsLargeArc,
                    SweepDirection = arc.SweepDirection
                },
                PolyLineSegment line => new PolyLineSegment { Points = CopyPoints(line.Points) },
                PolyBezierSegment curve => new PolyBezierSegment { Points = CopyPoints(curve.Points) },
                PolyQuadraticBezierSegment curve => new PolyQuadraticBezierSegment { Points = CopyPoints(curve.Points) },
                _ => throw new NotSupportedException($"Cannot copy path segment '{segment.GetType()}'.")
            });
        }
        return copy;
    }

    private static PointCollection CopyPoints(PointCollection points)
    {
        var copy = new PointCollection();
        foreach (var point in points)
            copy.Add(point);
        return copy;
    }
}

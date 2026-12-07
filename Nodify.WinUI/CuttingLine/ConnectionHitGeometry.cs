using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;

namespace Nodify;

/// <summary>Intersects a cut with the same outlines and fill figures used to render a connection.</summary>
internal static class ConnectionHitGeometry
{
    private const double CurveTolerance = 0.1;
    private const double CurveToleranceSquared = CurveTolerance * CurveTolerance;

    internal static bool Intersects(Geometry? geometry, Point start, Point end, double strokeThickness,
        bool includeFill = false, GeneralTransform? transform = null)
    {
        if (geometry == null || (!includeFill && strokeThickness <= 0))
            return false;

        double strokeRadius = Math.Max(0, strokeThickness / 2);
        // WinUI can omit unfilled and degenerate figures from Bounds, even when other
        // figures in the same path contribute a nonempty bounds (for example an arrow).
        if (geometry is not (PathGeometry or GeometryGroup))
        {
            var bounds = geometry.Bounds;
            if (bounds.Width > 0 && bounds.Height > 0)
            {
                if (transform != null)
                    bounds = transform.TransformBounds(bounds);
                if (!BoundsOverlap(bounds, start, end, strokeRadius + CurveTolerance))
                    return false;
            }
        }

        var tester = new Intersector(start, end, strokeRadius, includeFill);
        Func<Point, Point>? applyTransform = transform == null ? null : transform.TransformPoint;
        TestGeometry(geometry, applyTransform, ref tester);
        FillRule fillRule = geometry switch
        {
            PathGeometry path => path.FillRule,
            GeometryGroup group => group.FillRule,
            _ => FillRule.Nonzero
        };
        return tester.Hit || tester.IsInside(fillRule);
    }

    internal static Rect GetBounds(PathGeometry geometry)
    {
        var measurer = new Intersector(default, default, 0, testFill: false, measureBounds: true);
        TestGeometry(geometry, null, ref measurer);
        return measurer.Bounds;
    }

    internal static bool IntersectsVisual(FrameworkElement element, Point start, Point end)
    {
        if (!element.IsHitTestVisible || element.Visibility != Visibility.Visible)
            return false;
        if (element is Shape shape)
            return IntersectsShape(shape, start, end);

        int childCount = VisualTreeHelper.GetChildrenCount(element);
        for (int i = childCount - 1; i >= 0; i--)
        {
            if (VisualTreeHelper.GetChild(element, i) is not FrameworkElement child)
                continue;
            GeneralTransform fromParent = element.TransformToVisual(child);
            if (IntersectsVisual(child, fromParent.TransformPoint(start), fromParent.TransformPoint(end)))
                return true;
        }
        return false;
    }

    private static bool IntersectsShape(Shape shape, Point start, Point end)
    {
        double thickness = shape.Stroke == null ? 0 : shape.StrokeThickness;
        bool includeFill = shape.Fill != null;
        if (thickness <= 0 && !includeFill)
            return false;
        if (shape is Path path)
            return Intersects(path.Data, start, end, thickness, includeFill, path.GeometryTransform);

        var tester = new Intersector(start, end, thickness / 2, includeFill);
        GeneralTransform? transform = shape.GeometryTransform;
        Func<Point, Point>? applyTransform = transform == null ? null : transform.TransformPoint;
        switch (shape)
        {
            case Line line:
                tester.Segment(Apply(applyTransform, new Point(line.X1, line.Y1)), Apply(applyTransform, new Point(line.X2, line.Y2)));
                break;
            case Polygon polygon:
                TestPoints(polygon.Points, applyTransform, close: true, filled: true, ref tester);
                return tester.Hit || tester.IsInside(polygon.FillRule);
            case Polyline polyline:
                TestPoints(polyline.Points, applyTransform, close: false, filled: true, ref tester);
                return tester.Hit || tester.IsInside(polyline.FillRule);
            case Rectangle or Ellipse:
                double inset = thickness / 2;
                double width = Math.Max(0, shape.ActualWidth - thickness);
                double height = Math.Max(0, shape.ActualHeight - thickness);
                if (shape is Ellipse)
                    TestEllipse(new Point(inset + width / 2, inset + height / 2), width / 2, height / 2, null, ref tester);
                else if (shape is Rectangle rectangle && rectangle.RadiusX > 0 && rectangle.RadiusY > 0)
                    TestRoundedRectangle(new Rect(inset, inset, width, height), rectangle.RadiusX, rectangle.RadiusY, ref tester);
                else
                    TestRectangle(new Rect(inset, inset, width, height), null, ref tester);
                break;
            default:
                return false;
        }
        return tester.Hit || tester.IsInside(FillRule.Nonzero);
    }

    private static void TestGeometry(Geometry geometry, Func<Point, Point>? parentTransform, ref Intersector tester)
    {
        Func<Point, Point>? transform = parentTransform;
        if (geometry.Transform is { } ownTransform)
            transform = parentTransform == null
                ? ownTransform.TransformPoint
                : point => parentTransform(ownTransform.TransformPoint(point));
        switch (geometry)
        {
            case LineGeometry line:
                tester.Segment(Apply(transform, line.StartPoint), Apply(transform, line.EndPoint));
                break;
            case RectangleGeometry rectangle:
                TestRectangle(rectangle.Rect, transform, ref tester);
                break;
            case EllipseGeometry ellipse:
                TestEllipse(ellipse.Center, ellipse.RadiusX, ellipse.RadiusY, transform, ref tester);
                break;
            case PathGeometry path:
                foreach (var figure in path.Figures)
                {
                    TestFigure(figure, transform, ref tester);
                    if (tester.Hit)
                        break;
                }
                break;
            case GeometryGroup group:
                foreach (var child in group.Children)
                {
                    TestGeometry(child, transform, ref tester);
                    if (tester.Hit)
                        break;
                }
                break;
        }
    }

    private static void TestFigure(PathFigure figure, Func<Point, Point>? transform, ref Intersector tester)
    {
        Point current = figure.StartPoint;
        if (tester.MeasureBounds)
            tester.Include(Apply(transform, current));
        bool fill = tester.TestFill && figure.IsFilled;
        foreach (var segment in figure.Segments)
        {
            switch (segment)
            {
                case LineSegment line:
                    TestLine(current, line.Point, transform, fill, ref tester);
                    current = line.Point;
                    break;
                case BezierSegment cubic:
                    TestCubic(Apply(transform, current), Apply(transform, cubic.Point1), Apply(transform, cubic.Point2),
                        Apply(transform, cubic.Point3), fill, 0, ref tester);
                    current = cubic.Point3;
                    break;
                case QuadraticBezierSegment quadratic:
                    TestQuadratic(current, quadratic.Point1, quadratic.Point2, transform, fill, ref tester);
                    current = quadratic.Point2;
                    break;
                case PolyLineSegment polyline:
                    foreach (Point point in polyline.Points)
                    {
                        TestLine(current, point, transform, fill, ref tester);
                        current = point;
                        if (tester.Hit)
                            break;
                    }
                    break;
                case PolyBezierSegment polyCubic:
                    for (int i = 0; i + 2 < polyCubic.Points.Count && !tester.Hit; i += 3)
                    {
                        Point to = polyCubic.Points[i + 2];
                        TestCubic(Apply(transform, current), Apply(transform, polyCubic.Points[i]),
                            Apply(transform, polyCubic.Points[i + 1]), Apply(transform, to), fill, 0, ref tester);
                        current = to;
                    }
                    break;
                case PolyQuadraticBezierSegment polyQuadratic:
                    for (int i = 0; i + 1 < polyQuadratic.Points.Count && !tester.Hit; i += 2)
                    {
                        Point to = polyQuadratic.Points[i + 1];
                        TestQuadratic(current, polyQuadratic.Points[i], to, transform, fill, ref tester);
                        current = to;
                    }
                    break;
                case ArcSegment arc:
                    TestArc(current, arc, transform, fill, ref tester);
                    current = arc.Point;
                    break;
            }
            if (tester.Hit)
                return;
        }
        if (figure.IsClosed || fill)
            tester.Segment(Apply(transform, current), Apply(transform, figure.StartPoint), fill, figure.IsClosed);
    }

    private static void TestLine(Point from, Point to, Func<Point, Point>? transform, bool fill, ref Intersector tester) =>
        tester.Segment(Apply(transform, from), Apply(transform, to), fill);

    private static void TestPoints(IList<Point> points, Func<Point, Point>? transform, bool close, bool filled, ref Intersector tester)
    {
        if (points.Count < 2)
            return;
        bool fill = tester.TestFill && filled;
        Point first = Apply(transform, points[0]);
        Point current = first;
        for (int i = 1; i < points.Count; i++)
        {
            Point next = Apply(transform, points[i]);
            tester.Segment(current, next, fill);
            if (tester.Hit)
                return;
            current = next;
        }
        if (close || fill)
            tester.Segment(current, first, fill, close);
    }

    private static void TestQuadratic(Point start, Point control, Point end,
        Func<Point, Point>? transform, bool fill, ref Intersector tester) =>
        TestCubic(Apply(transform, start), Apply(transform, Lerp(start, control, 2d / 3)),
            Apply(transform, Lerp(end, control, 2d / 3)), Apply(transform, end), fill, 0, ref tester);

    private static void TestCubic(Point start, Point control1, Point control2, Point end,
        bool fill, int depth, ref Intersector tester)
    {
        if (!fill && !tester.MeasureBounds && !tester.Overlaps(start, control1, control2, end))
            return;
        if (depth >= 14 || DistanceSquared(control1, start, end) <= CurveToleranceSquared &&
            DistanceSquared(control2, start, end) <= CurveToleranceSquared)
        {
            tester.Segment(start, end, fill);
            return;
        }
        Point first = Lerp(start, control1, 0.5);
        Point middle = Lerp(control1, control2, 0.5);
        Point last = Lerp(control2, end, 0.5);
        Point left = Lerp(first, middle, 0.5);
        Point right = Lerp(middle, last, 0.5);
        Point half = Lerp(left, right, 0.5);
        TestCubic(start, first, left, half, fill, depth + 1, ref tester);
        if (!tester.Hit)
            TestCubic(half, right, last, end, fill, depth + 1, ref tester);
    }

    private static void TestRectangle(Rect rectangle, Func<Point, Point>? transform, ref Intersector tester)
    {
        Point a = Apply(transform, new Point(rectangle.Left, rectangle.Top));
        Point b = Apply(transform, new Point(rectangle.Right, rectangle.Top));
        Point c = Apply(transform, new Point(rectangle.Right, rectangle.Bottom));
        Point d = Apply(transform, new Point(rectangle.Left, rectangle.Bottom));
        tester.Segment(a, b, tester.TestFill);
        tester.Segment(b, c, tester.TestFill);
        tester.Segment(c, d, tester.TestFill);
        tester.Segment(d, a, tester.TestFill);
    }

    private static void TestEllipse(Point center, double rx, double ry, Func<Point, Point>? transform, ref Intersector tester)
    {
        Point start = Apply(transform, new Point(center.X + rx, center.Y));
        TestEllipseArc(center, rx, ry, 1, 0, 0, Math.Tau, start, start, transform, tester.TestFill, ref tester);
    }

    private static void TestRoundedRectangle(Rect rectangle, double radiusX, double radiusY, ref Intersector tester)
    {
        double rx = Math.Min(radiusX, rectangle.Width / 2);
        double ry = Math.Min(radiusY, rectangle.Height / 2);
        double x1 = rectangle.Left, x2 = rectangle.Right, y1 = rectangle.Top, y2 = rectangle.Bottom;
        Point topLeft = new(x1 + rx, y1);
        Point topRight = new(x2 - rx, y1);
        Point rightTop = new(x2, y1 + ry);
        Point rightBottom = new(x2, y2 - ry);
        Point bottomRight = new(x2 - rx, y2);
        Point bottomLeft = new(x1 + rx, y2);
        Point leftBottom = new(x1, y2 - ry);
        Point leftTop = new(x1, y1 + ry);
        bool fill = tester.TestFill;
        tester.Segment(topLeft, topRight, fill);
        TestEllipseArc(new Point(x2 - rx, y1 + ry), rx, ry, 1, 0, -Math.PI / 2, Math.PI / 2,
            topRight, rightTop, null, fill, ref tester);
        tester.Segment(rightTop, rightBottom, fill);
        TestEllipseArc(new Point(x2 - rx, y2 - ry), rx, ry, 1, 0, 0, Math.PI / 2,
            rightBottom, bottomRight, null, fill, ref tester);
        tester.Segment(bottomRight, bottomLeft, fill);
        TestEllipseArc(new Point(x1 + rx, y2 - ry), rx, ry, 1, 0, Math.PI / 2, Math.PI / 2,
            bottomLeft, leftBottom, null, fill, ref tester);
        tester.Segment(leftBottom, leftTop, fill);
        TestEllipseArc(new Point(x1 + rx, y1 + ry), rx, ry, 1, 0, Math.PI, Math.PI / 2,
            leftTop, topLeft, null, fill, ref tester);
    }

    private static void TestArc(Point from, ArcSegment arc, Func<Point, Point>? transform, bool fill, ref Intersector tester)
    {
        Point to = arc.Point;
        if (from == to)
            return;
        double rx = Math.Abs(arc.Size.Width), ry = Math.Abs(arc.Size.Height);
        if (rx == 0 || ry == 0)
        {
            TestLine(from, to, transform, fill, ref tester);
            return;
        }

        // XAML stores arc endpoints. Convert them to an ellipse center and signed sweep.
        double rotation = arc.RotationAngle * Math.PI / 180;
        double cos = Math.Cos(rotation), sin = Math.Sin(rotation);
        double dx = (from.X - to.X) / 2, dy = (from.Y - to.Y) / 2;
        double nx = (cos * dx + sin * dy) / rx, ny = (-sin * dx + cos * dy) / ry;
        double scale = nx * nx + ny * ny;
        if (scale > 1)
        {
            double radiusScale = Math.Sqrt(scale);
            rx *= radiusScale;
            ry *= radiusScale;
            nx /= radiusScale;
            ny /= radiusScale;
            scale = nx * nx + ny * ny;
        }
        bool clockwise = arc.SweepDirection == SweepDirection.Clockwise;
        double sign = clockwise == arc.IsLargeArc ? -1 : 1;
        double factor = sign * Math.Sqrt(Math.Max(0, (1 - scale) / scale));
        double cx = factor * ny, cy = -factor * nx;
        var center = new Point(
            (from.X + to.X) / 2 + cos * rx * cx - sin * ry * cy,
            (from.Y + to.Y) / 2 + sin * rx * cx + cos * ry * cy);
        double begin = Math.Atan2(ny - cy, nx - cx);
        double sweep = Math.Atan2(-ny - cy, -nx - cx) - begin;
        if (clockwise && sweep < 0)
            sweep += Math.Tau;
        else if (!clockwise && sweep > 0)
            sweep -= Math.Tau;
        TestEllipseArc(center, rx, ry, cos, sin, begin, sweep,
            Apply(transform, from), Apply(transform, to), transform, fill, ref tester);
    }

    private static void TestEllipseArc(Point center, double rx, double ry, double cos, double sin,
        double begin, double sweep, Point start, Point end, Func<Point, Point>? transform, bool fill, ref Intersector tester)
    {
        if (tester.Hit)
            return;

        double scale = 1;
        if (transform != null)
        {
            Point origin = transform(default);
            scale = Math.Sqrt(SquaredLength(origin, transform(new Point(1, 0))) +
                SquaredLength(origin, transform(new Point(0, 1))));
        }
        double maxRadius = Math.Max(CurveTolerance, Math.Max(rx, ry) * scale);
        double step = 2 * Math.Acos(1 - CurveTolerance / maxRadius);
        int segments = (int)Math.Clamp(Math.Ceiling(Math.Abs(sweep) / step), 4, 2048);
        Point current = start;
        for (int i = 1; i < segments && !tester.Hit; i++)
        {
            double angle = begin + sweep * i / segments;
            double x = rx * Math.Cos(angle), y = ry * Math.Sin(angle);
            Point next = Apply(transform, new Point(center.X + cos * x - sin * y, center.Y + sin * x + cos * y));
            tester.Segment(current, next, fill);
            current = next;
        }
        tester.Segment(current, end, fill);
    }

    private static bool BoundsOverlap(Rect bounds, Point start, Point end, double radius) =>
        Math.Max(start.X, end.X) + radius >= bounds.Left && Math.Min(start.X, end.X) - radius <= bounds.Right &&
        Math.Max(start.Y, end.Y) + radius >= bounds.Top && Math.Min(start.Y, end.Y) - radius <= bounds.Bottom;

    private static Point Apply(Func<Point, Point>? transform, Point point) => transform == null ? point : transform(point);

    private static Point Lerp(Point first, Point second, double t) =>
        new(first.X + (second.X - first.X) * t, first.Y + (second.Y - first.Y) * t);

    private static double SquaredLength(Point a, Point b)
    {
        double x = b.X - a.X, y = b.Y - a.Y;
        return x * x + y * y;
    }

    private static double DistanceSquared(Point point, Point start, Point end)
    {
        double width = end.X - start.X, height = end.Y - start.Y;
        double length = width * width + height * height;
        if (length == 0)
            return SquaredLength(point, start);
        double ratio = Math.Clamp(((point.X - start.X) * width + (point.Y - start.Y) * height) / length, 0, 1);
        double dx = point.X - (start.X + ratio * width), dy = point.Y - (start.Y + ratio * height);
        return dx * dx + dy * dy;
    }

    private static double Cross(Point start, Point end, Point point) =>
        (end.X - start.X) * (point.Y - start.Y) - (end.Y - start.Y) * (point.X - start.X);

    private static bool Straddles(double first, double second) =>
        first > 0 && second < 0 || first < 0 && second > 0;

    private struct Intersector
    {
        private readonly Point _start;
        private readonly Point _end;
        private readonly double _radius;
        private int _winding;
        private double _left;
        private double _top;
        private double _right;
        private double _bottom;

        internal bool Hit { get; private set; }
        internal readonly bool TestFill { get; }
        internal readonly bool MeasureBounds { get; }
        internal readonly Rect Bounds => double.IsPositiveInfinity(_left)
            ? default
            : new Rect(_left, _top, _right - _left, _bottom - _top);

        internal Intersector(Point start, Point end, double radius, bool testFill, bool measureBounds = false)
        {
            _start = start;
            _end = end;
            _radius = radius;
            TestFill = testFill;
            MeasureBounds = measureBounds;
            _left = _top = double.PositiveInfinity;
            _right = _bottom = double.NegativeInfinity;
        }

        internal readonly bool IsInside(FillRule fillRule) =>
            fillRule == FillRule.Nonzero ? _winding != 0 : (_winding & 1) != 0;

        internal readonly bool Overlaps(Point a, Point b, Point c, Point d)
        {
            double minX = Math.Min(Math.Min(a.X, b.X), Math.Min(c.X, d.X));
            double minY = Math.Min(Math.Min(a.Y, b.Y), Math.Min(c.Y, d.Y));
            double maxX = Math.Max(Math.Max(a.X, b.X), Math.Max(c.X, d.X));
            double maxY = Math.Max(Math.Max(a.Y, b.Y), Math.Max(c.Y, d.Y));
            return Math.Max(_start.X, _end.X) + _radius >= minX && Math.Min(_start.X, _end.X) - _radius <= maxX &&
                Math.Max(_start.Y, _end.Y) + _radius >= minY && Math.Min(_start.Y, _end.Y) - _radius <= maxY;
        }

        internal void Segment(Point a, Point b, bool fill = false, bool stroke = true)
        {
            if (MeasureBounds)
            {
                Include(a);
                Include(b);
                return;
            }
            if (Hit || (!fill && (!stroke || _radius <= 0)))
                return;

            double crossStart = Cross(a, b, _start);
            if (fill)
            {
                if (a.Y <= _start.Y && b.Y > _start.Y && crossStart > 0)
                    _winding++;
                else if (a.Y > _start.Y && b.Y <= _start.Y && crossStart < 0)
                    _winding--;
            }
            double squared = stroke ? _radius * _radius : 0;
            Hit = Straddles(crossStart, Cross(a, b, _end)) && Straddles(Cross(_start, _end, a), Cross(_start, _end, b)) ||
                DistanceSquared(_start, a, b) <= squared || DistanceSquared(_end, a, b) <= squared ||
                DistanceSquared(a, _start, _end) <= squared || DistanceSquared(b, _start, _end) <= squared;
        }

        internal void Include(Point point)
        {
            _left = Math.Min(_left, point.X);
            _top = Math.Min(_top, point.Y);
            _right = Math.Max(_right, point.X);
            _bottom = Math.Max(_bottom, point.Y);
        }
    }
}

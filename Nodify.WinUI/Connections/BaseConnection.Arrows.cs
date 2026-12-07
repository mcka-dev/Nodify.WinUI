using System;
using System.Diagnostics;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;

namespace Nodify;

public abstract partial class BaseConnection
{
    private int _nextDirectionalFigure;
    private DispatcherQueueTimer? _arrowAnimation;
    private double? _animationDuration;
    private double? _animationPhase;
    private long _animationStart;
    private double _animationFrom;

    private void InitializeGeometry()
    {
        Loaded += (_, _) => StartArrowTimer();
        Unloaded += (_, _) => StopArrowTimer();
    }

    /// <summary>Starts a repeating movement of the directional arrows along the connection.</summary>
    public void StartAnimation(double duration = 1.5d)
    {
        if (!double.IsFinite(duration) || duration < 0)
            throw new ArgumentOutOfRangeException(nameof(duration));

        StopArrowTimer();
        _animationDuration = duration;
        StartArrowTimer();
    }

    /// <summary>Stops directional arrow animation and restores the configured offset.</summary>
    public void StopAnimation()
    {
        _animationDuration = null;
        StopArrowTimer();
    }

    private static void OnAnimationEnabledChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var connection = (BaseConnection)sender;
        if ((bool)args.NewValue)
            connection.StartAnimation(connection.DirectionalArrowsAnimationDuration);
        else
            connection.StopAnimation();
    }

    private static void OnAnimationDurationChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var connection = (BaseConnection)sender;
        if (connection.IsAnimatingDirectionalArrows)
            connection.StartAnimation((double)args.NewValue);
    }

    private void StartArrowTimer()
    {
        if (_arrowAnimation != null || _animationDuration is not > 0 || !IsLoaded)
            return;

        var timer = DispatcherQueue.CreateTimer();
        timer.Interval = TimeSpan.FromMilliseconds(16);
        _animationFrom = DirectionalArrowsOffset;
        _animationStart = Stopwatch.GetTimestamp();
        timer.Tick += OnArrowAnimationTick;
        _arrowAnimation = timer;
        timer.Start();
    }

    private void OnArrowAnimationTick(DispatcherQueueTimer sender, object args)
    {
        if (_animationDuration is not > 0)
            return;

        double duration = _animationDuration.Value;
        double elapsed = Stopwatch.GetElapsedTime(_animationStart).TotalSeconds;
        _animationPhase = _animationFrom + (elapsed % duration) / duration;
        RefreshDirectionalArrows();
    }

    private void StopArrowTimer()
    {
        if (_arrowAnimation is { } timer)
        {
            timer.Stop();
            timer.Tick -= OnArrowAnimationTick;
            _arrowAnimation = null;
        }
        if (_animationPhase.HasValue)
        {
            _animationPhase = null;
            RefreshDirectionalArrows();
        }
    }

    protected double GetDirectionalArrowPhase(uint index)
    {
        double phase = ((index + 1d) / (DirectionalArrowsCount + 1d) + DirectionalArrowsOffset) % 1;
        return phase < 0 ? phase + 1 : phase;
    }

    protected virtual void DrawDirectionalArrowheadGeometry(PathGeometry geometry, Point direction, Point location)
    {
        double length = Math.Sqrt((double)direction.X * direction.X + (double)direction.Y * direction.Y);
        if (length == 0 || !double.IsFinite(length) || !double.IsFinite(location.X) || !double.IsFinite(location.Y))
            return;

        double x = direction.X / length;
        double y = direction.Y / length;
        var size = ArrowSize;
        double middleX = location.X + x * size.Width;
        double middleY = location.Y + y * size.Width;
        double crossX = y * size.Height / 2;
        double crossY = -x * size.Height / 2;
        var from = new Point(middleX + crossX, middleY + crossY);
        var to = new Point(middleX - crossX, middleY - crossY);

        // Keep the existing figures and segments during the animation.
        if (_nextDirectionalFigure < geometry.Figures.Count &&
            geometry.Figures[_nextDirectionalFigure] is { Segments.Count: 2 } figure &&
            figure.Segments[0] is LineSegment first && figure.Segments[1] is LineSegment second)
        {
            figure.StartPoint = location;
            first.Point = from;
            second.Point = to;
        }
        else
        {
            AddPolygon(geometry, location, from, to);
        }
        _nextDirectionalFigure++;
    }

    protected virtual void DrawArrowGeometry(PathGeometry geometry, Point source, Point target,
        ConnectionDirection arrowDirection = ConnectionDirection.Forward, ArrowHeadShape shape = ArrowHeadShape.Arrowhead,
        Orientation orientation = Orientation.Horizontal)
    {
        switch (shape)
        {
            case ArrowHeadShape.Ellipse:
                DrawEllipseArrowhead(geometry, source, target, arrowDirection, orientation);
                break;
            case ArrowHeadShape.Rectangle:
                DrawRectangleArrowhead(geometry, source, target, arrowDirection, orientation);
                break;
            default:
                DrawDefaultArrowhead(geometry, source, target, arrowDirection, orientation);
                break;
        }
    }

    protected virtual void DrawDefaultArrowhead(PathGeometry geometry, Point source, Point target,
        ConnectionDirection arrowDirection = ConnectionDirection.Forward, Orientation orientation = Orientation.Horizontal)
    {
        double direction = arrowDirection == ConnectionDirection.Forward ? 1 : -1;
        var size = ArrowSize;
        double along = -(orientation == Orientation.Horizontal ? size.Width : size.Height) * direction;
        double halfCross = (orientation == Orientation.Horizontal ? size.Height : size.Width) / 2;
        double across = orientation == Orientation.Horizontal ? halfCross : -halfCross;
        AddPolygon(geometry, target, Offset(target, along, across, orientation), Offset(target, along, -across, orientation));
    }

    protected virtual void DrawRectangleArrowhead(PathGeometry geometry, Point source, Point target,
        ConnectionDirection arrowDirection = ConnectionDirection.Forward, Orientation orientation = Orientation.Horizontal)
    {
        double direction = arrowDirection == ConnectionDirection.Forward ? 1 : -1;
        var size = ArrowSize;
        double along = -(orientation == Orientation.Horizontal ? size.Width : size.Height) * direction;
        double halfCross = (orientation == Orientation.Horizontal ? size.Height : size.Width) / 2;
        double across = orientation == Orientation.Horizontal ? halfCross : -halfCross;
        AddPolygon(geometry, target, Offset(target, 0, across, orientation), Offset(target, along, across, orientation),
            Offset(target, along, -across, orientation), Offset(target, 0, -across, orientation));
    }

    protected virtual void DrawEllipseArrowhead(PathGeometry geometry, Point source, Point target,
        ConnectionDirection arrowDirection = ConnectionDirection.Forward, Orientation orientation = Orientation.Horizontal)
    {
        const double controlPointRatio = 0.55228474983079356;
        double direction = arrowDirection == ConnectionDirection.Forward ? 1 : -1;
        double radiusX = ArrowSize.Width / 2;
        double radiusY = ArrowSize.Height / 2;
        double centerX = orientation == Orientation.Horizontal ? target.X - radiusX * direction : target.X;
        double centerY = orientation == Orientation.Vertical ? target.Y - radiusY * direction : target.Y;
        double controlX = radiusX * controlPointRatio;
        double controlY = radiusY * controlPointRatio;
        var figure = new PathFigure { StartPoint = new Point(centerX, centerY - radiusY), IsFilled = true, IsClosed = true };
        AddCorner(controlX, -radiusY, radiusX, -controlY, radiusX, 0);
        AddCorner(radiusX, controlY, controlX, radiusY, 0, radiusY);
        AddCorner(-controlX, radiusY, -radiusX, controlY, -radiusX, 0);
        AddCorner(-radiusX, -controlY, -controlX, -radiusY, 0, -radiusY);
        geometry.Figures.Add(figure);

        void AddCorner(double x1, double y1, double x2, double y2, double x3, double y3) =>
            figure.Segments.Add(new BezierSegment
            {
                Point1 = new Point(centerX + x1, centerY + y1),
                Point2 = new Point(centerX + x2, centerY + y2),
                Point3 = new Point(centerX + x3, centerY + y3)
            });
    }

    protected static void AddPolygon(PathGeometry geometry, Point start, params ReadOnlySpan<Point> points)
    {
        var figure = new PathFigure { StartPoint = start, IsFilled = true, IsClosed = true };
        foreach (var point in points)
            figure.Segments.Add(new LineSegment { Point = point });
        geometry.Figures.Add(figure);
    }
}

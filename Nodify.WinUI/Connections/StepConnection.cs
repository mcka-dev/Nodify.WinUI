using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;

namespace Nodify;

/// <summary>Draws orthogonal segments between connectors on the specified sides.</summary>
public partial class StepConnection : LineConnection
{
    public static readonly DependencyProperty SourcePositionProperty = DependencyProperty.Register(
        nameof(SourcePosition), typeof(ConnectorPosition), typeof(StepConnection),
        new PropertyMetadata(ConnectorPosition.Right, OnConnectorPositionChanged));

    public static readonly DependencyProperty TargetPositionProperty = DependencyProperty.Register(
        nameof(TargetPosition), typeof(ConnectorPosition), typeof(StepConnection),
        new PropertyMetadata(ConnectorPosition.Left, OnConnectorPositionChanged));

    public StepConnection() => DefaultStyleKey = typeof(StepConnection);

    public ConnectorPosition SourcePosition
    {
        get => (ConnectorPosition)GetValue(SourcePositionProperty);
        set => SetValue(SourcePositionProperty, value);
    }

    public ConnectorPosition TargetPosition
    {
        get => (ConnectorPosition)GetValue(TargetPositionProperty);
        set => SetValue(TargetPositionProperty, value);
    }

    private static void OnConnectorPositionChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var connection = (StepConnection)sender;
        connection.SourceOrientation = connection.CoerceSourceOrientation(connection.SourceOrientation);
        connection.TargetOrientation = connection.CoerceTargetOrientation(connection.TargetOrientation);
        connection.Direction = connection.CoerceDirection(connection.Direction);
        connection.InvalidateConnectionGeometry();
    }

    protected override Orientation CoerceSourceOrientation(Orientation orientation) => GetOrientation(SourcePosition);

    protected override Orientation CoerceTargetOrientation(Orientation orientation) => GetOrientation(TargetPosition);

    protected override ConnectionDirection CoerceDirection(ConnectionDirection direction) =>
        TargetPosition is ConnectorPosition.Left or ConnectorPosition.Top ? ConnectionDirection.Forward : ConnectionDirection.Backward;

    protected override (Point SourceOffset, Point TargetOffset) GetOffset()
    {
        var (source, target) = base.GetOffset();
        var direction = GetConnectorDirection(SourcePosition);
        return (new Point(Math.CopySign(source.X, direction.X), Math.CopySign(source.Y, direction.Y)), target);
    }

    protected override PathGeometry DrawLineGeometry(Point source, Point target)
    {
        var (p0, p1, p2, p3) = GetLinePoints(source, target);
        var figure = new PathFigure { StartPoint = source, IsFilled = false };
        if (CornerRadius > 0)
        {
            AddSmoothCorner(figure, source, p0, p1, CornerRadius);
            if (p1 == p2)
            {
                AddSmoothCorner(figure, p0, p1, p3, CornerRadius);
            }
            else
            {
                AddSmoothCorner(figure, p0, p1, p2, CornerRadius);
                AddSmoothCorner(figure, p1, p2, p3, CornerRadius);
            }
            AddSmoothCorner(figure, p2, p3, target, CornerRadius);
        }
        else
        {
            figure.Segments.Add(new LineSegment { Point = p0 });
            figure.Segments.Add(new LineSegment { Point = p1 });
            figure.Segments.Add(new LineSegment { Point = p2 });
            figure.Segments.Add(new LineSegment { Point = p3 });
        }
        figure.Segments.Add(new LineSegment { Point = target });
        return CreatePath(figure);
    }

    protected override (Point Start, Point End) GetArrowOrigins(Point source, Point target)
    {
        if (Spacing >= 1)
            return base.GetArrowOrigins(source, target);

        var (_, p1, p2, _) = GetLinePoints(source, target);
        return (p1, p2);
    }

    protected override Point GetTextCenter(Point source, Point target)
    {
        var (p0, p1, p2, p3) = GetLinePoints(source, target);
        double first = DistanceSquared(p0, p1);
        double middle = DistanceSquared(p1, p2);
        double last = DistanceSquared(p2, p3);
        double longest = Math.Max(first, Math.Max(middle, last));
        if (first == longest)
            return InterpolateLineSegment(p0, p1, 0.5);
        if (middle == longest)
            return InterpolateLineSegment(p1, p2, 0.5);
        return InterpolateLineSegment(p2, p3, 0.5);
    }

    protected override void DrawDirectionalArrowsGeometry(PathGeometry geometry, Point source, Point target)
    {
        var (p0, p1, p2, p3) = GetLinePoints(source, target);
        uint count = DirectionalArrowsCount;
        for (uint i = 0; i < count; i++)
        {
            var ((start, end), point) = InterpolateLine(p0, p1, p2, p3, GetDirectionalArrowPhase(i));
            DrawDirectionalArrowheadGeometry(geometry, new Point(start.X - end.X, start.Y - end.Y), point);
        }
    }

    private (Point P0, Point P1, Point P2, Point P3) GetLinePoints(Point source, Point target)
    {
        var sourceDirection = GetConnectorDirection(SourcePosition);
        var targetDirection = GetConnectorDirection(TargetPosition);
        var start = new Point(source.X + Spacing * sourceDirection.X, source.Y + Spacing * sourceDirection.Y);
        var end = new Point(target.X + Spacing * targetDirection.X, target.Y + Spacing * targetDirection.Y);
        double graphX = SourceOrientation == Orientation.Horizontal ? Math.Sign(end.X - start.X) : 0;
        double graphY = SourceOrientation == Orientation.Vertical ? Math.Sign(end.Y - start.Y) : 0;
        bool horizontal = graphX != 0;
        var sourceTarget = new Point(start.X, end.Y);
        var targetSource = new Point(end.X, start.Y);

        if (SourcePosition != TargetPosition && SourceOrientation == TargetOrientation)
        {
            var center = InterpolateLineSegment(start, end, 0.5);
            bool useVerticalSplit = horizontal ? sourceDirection.X == graphX : sourceDirection.Y != graphY;
            return useVerticalSplit
                ? (start, new Point(center.X, start.Y), new Point(center.X, end.Y), end)
                : (start, new Point(start.X, center.Y), new Point(end.X, center.Y), end);
        }

        var sameSidePoint = horizontal
            ? sourceDirection.X == graphX ? targetSource : sourceTarget
            : sourceDirection.Y == graphY ? sourceTarget : targetSource;
        if (SourcePosition == TargetPosition)
            return (start, sameSidePoint, sameSidePoint, end);

        bool sameDirection = horizontal ? sourceDirection.X == targetDirection.Y : sourceDirection.Y == targetDirection.X;
        bool startGreaterThanEnd = horizontal ? start.Y > end.Y : start.X > end.X;
        bool positiveDirection = horizontal ? sourceDirection.X == 1 : sourceDirection.Y == 1;
        bool flip = (sameDirection != startGreaterThanEnd) == positiveDirection;
        var corner = flip ? (horizontal ? sourceTarget : targetSource) : sameSidePoint;
        return (start, corner, corner, end);
    }

    private static Point GetConnectorDirection(ConnectorPosition position) => position switch
    {
        ConnectorPosition.Top => new Point(0, -1),
        ConnectorPosition.Left => new Point(-1, 0),
        ConnectorPosition.Bottom => new Point(0, 1),
        ConnectorPosition.Right => new Point(1, 0),
        _ => default
    };

    private static Orientation GetOrientation(ConnectorPosition position) =>
        position is ConnectorPosition.Left or ConnectorPosition.Right ? Orientation.Horizontal : Orientation.Vertical;
}

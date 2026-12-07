using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;

namespace Nodify;

public abstract partial class BaseConnection
{
    public static readonly DependencyProperty SourceProperty = DependencyProperty.Register(
        nameof(Source), typeof(Point), typeof(BaseConnection), new PropertyMetadata(default(Point), OnGeometryChanged));

    public static readonly DependencyProperty TargetProperty = DependencyProperty.Register(
        nameof(Target), typeof(Point), typeof(BaseConnection), new PropertyMetadata(default(Point), OnGeometryChanged));

    public static readonly DependencyProperty SourceOffsetProperty = DependencyProperty.Register(
        nameof(SourceOffset), typeof(Size), typeof(BaseConnection), new PropertyMetadata(new Size(14, 0), OnGeometryChanged));

    public static readonly DependencyProperty TargetOffsetProperty = DependencyProperty.Register(
        nameof(TargetOffset), typeof(Size), typeof(BaseConnection), new PropertyMetadata(new Size(14, 0), OnGeometryChanged));

    public static readonly DependencyProperty SourceOffsetModeProperty = DependencyProperty.Register(
        nameof(SourceOffsetMode), typeof(ConnectionOffsetMode), typeof(BaseConnection), new PropertyMetadata(ConnectionOffsetMode.Static, OnGeometryChanged));

    public static readonly DependencyProperty TargetOffsetModeProperty = DependencyProperty.Register(
        nameof(TargetOffsetMode), typeof(ConnectionOffsetMode), typeof(BaseConnection), new PropertyMetadata(ConnectionOffsetMode.Static, OnGeometryChanged));

    public static readonly DependencyProperty SourceOrientationProperty = DependencyProperty.Register(
        nameof(SourceOrientation), typeof(Orientation), typeof(BaseConnection), new PropertyMetadata(Orientation.Horizontal, OnSourceOrientationChanged));

    public static readonly DependencyProperty TargetOrientationProperty = DependencyProperty.Register(
        nameof(TargetOrientation), typeof(Orientation), typeof(BaseConnection), new PropertyMetadata(Orientation.Horizontal, OnTargetOrientationChanged));

    public static readonly DependencyProperty DirectionProperty = DependencyProperty.Register(
        nameof(Direction), typeof(ConnectionDirection), typeof(BaseConnection), new PropertyMetadata(ConnectionDirection.Forward, OnDirectionChanged));

    public static readonly DependencyProperty SpacingProperty = DependencyProperty.Register(
        nameof(Spacing), typeof(double), typeof(BaseConnection), new PropertyMetadata(0d, OnGeometryChanged));

    public static readonly DependencyProperty ArrowSizeProperty = DependencyProperty.Register(
        nameof(ArrowSize), typeof(Size), typeof(BaseConnection), new PropertyMetadata(new Size(8, 8), OnGeometryChanged));

    public static readonly DependencyProperty ArrowEndsProperty = DependencyProperty.Register(
        nameof(ArrowEnds), typeof(ArrowHeadEnds), typeof(BaseConnection), new PropertyMetadata(ArrowHeadEnds.End, OnGeometryChanged));

    public static readonly DependencyProperty ArrowShapeProperty = DependencyProperty.Register(
        nameof(ArrowShape), typeof(ArrowHeadShape), typeof(BaseConnection), new PropertyMetadata(ArrowHeadShape.Arrowhead, OnGeometryChanged));

    public static readonly DependencyProperty DirectionalArrowsCountProperty = DependencyProperty.Register(
        nameof(DirectionalArrowsCount), typeof(uint), typeof(BaseConnection), new PropertyMetadata(0u, OnArrowPhaseChanged));

    public static readonly DependencyProperty DirectionalArrowsOffsetProperty = DependencyProperty.Register(
        nameof(DirectionalArrowsOffset), typeof(double), typeof(BaseConnection), new PropertyMetadata(0d, OnArrowPhaseChanged));

    public static readonly DependencyProperty IsAnimatingDirectionalArrowsProperty = DependencyProperty.Register(
        nameof(IsAnimatingDirectionalArrows), typeof(bool), typeof(BaseConnection), new PropertyMetadata(false, OnAnimationEnabledChanged));

    public static readonly DependencyProperty DirectionalArrowsAnimationDurationProperty = DependencyProperty.Register(
        nameof(DirectionalArrowsAnimationDuration), typeof(double), typeof(BaseConnection), new PropertyMetadata(2d, OnAnimationDurationChanged));

    private PathGeometry? _connectionGeometry;
    private Point _pathSource;
    private Point _pathTarget;
    private int _staticFigureCount;
    private int _lineFigureCount;

    public Point Source
    {
        get => (Point)GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    public Point Target
    {
        get => (Point)GetValue(TargetProperty);
        set => SetValue(TargetProperty, value);
    }

    public Size SourceOffset
    {
        get => (Size)GetValue(SourceOffsetProperty);
        set => SetValue(SourceOffsetProperty, value);
    }

    public Size TargetOffset
    {
        get => (Size)GetValue(TargetOffsetProperty);
        set => SetValue(TargetOffsetProperty, value);
    }

    public ConnectionOffsetMode SourceOffsetMode
    {
        get => (ConnectionOffsetMode)GetValue(SourceOffsetModeProperty);
        set => SetValue(SourceOffsetModeProperty, value);
    }

    public ConnectionOffsetMode TargetOffsetMode
    {
        get => (ConnectionOffsetMode)GetValue(TargetOffsetModeProperty);
        set => SetValue(TargetOffsetModeProperty, value);
    }

    public Orientation SourceOrientation
    {
        get => (Orientation)GetValue(SourceOrientationProperty);
        set => SetValue(SourceOrientationProperty, value);
    }

    public Orientation TargetOrientation
    {
        get => (Orientation)GetValue(TargetOrientationProperty);
        set => SetValue(TargetOrientationProperty, value);
    }

    public ConnectionDirection Direction
    {
        get => (ConnectionDirection)GetValue(DirectionProperty);
        set => SetValue(DirectionProperty, value);
    }

    public double Spacing
    {
        get => (double)GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    public Size ArrowSize
    {
        get => (Size)GetValue(ArrowSizeProperty);
        set => SetValue(ArrowSizeProperty, value);
    }

    public ArrowHeadEnds ArrowEnds
    {
        get => (ArrowHeadEnds)GetValue(ArrowEndsProperty);
        set => SetValue(ArrowEndsProperty, value);
    }

    public ArrowHeadShape ArrowShape
    {
        get => (ArrowHeadShape)GetValue(ArrowShapeProperty);
        set => SetValue(ArrowShapeProperty, value);
    }

    public uint DirectionalArrowsCount
    {
        get => (uint)GetValue(DirectionalArrowsCountProperty);
        set => SetValue(DirectionalArrowsCountProperty, value);
    }

    public double DirectionalArrowsOffset
    {
        get => _animationPhase ?? (double)GetValue(DirectionalArrowsOffsetProperty);
        set => SetValue(DirectionalArrowsOffsetProperty, value);
    }

    public bool IsAnimatingDirectionalArrows
    {
        get => (bool)GetValue(IsAnimatingDirectionalArrowsProperty);
        set => SetValue(IsAnimatingDirectionalArrowsProperty, value);
    }

    public double DirectionalArrowsAnimationDuration
    {
        get => (double)GetValue(DirectionalArrowsAnimationDurationProperty);
        set => SetValue(DirectionalArrowsAnimationDurationProperty, value);
    }

    /// <summary>Provides the rendered lines, curves and arrow figures in graph coordinates.</summary>
    public PathGeometry ConnectionGeometry
    {
        get
        {
            if (_connectionGeometry is null)
                RebuildGeometry();

            return _connectionGeometry!;
        }
    }

    /// <summary>Gets the number of figures preceding the arrows in <see cref="ConnectionGeometry"/>.</summary>
    public int LineFigureCount
    {
        get
        {
            _ = ConnectionGeometry;
            return _lineFigureCount;
        }
    }

    private static void OnGeometryChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args) =>
        ((BaseConnection)sender).InvalidateConnectionGeometry();

    private static void OnArrowPhaseChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args) =>
        ((BaseConnection)sender).RefreshDirectionalArrows();

    private static void OnSourceOrientationChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var connection = (BaseConnection)sender;
        var orientation = (Orientation)args.NewValue;
        var coerced = connection.CoerceSourceOrientation(orientation);
        if (coerced != orientation)
            connection.SetValue(SourceOrientationProperty, coerced);
        else
            connection.InvalidateConnectionGeometry();
    }

    private static void OnTargetOrientationChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var connection = (BaseConnection)sender;
        var orientation = (Orientation)args.NewValue;
        var coerced = connection.CoerceTargetOrientation(orientation);
        if (coerced != orientation)
            connection.SetValue(TargetOrientationProperty, coerced);
        else
            connection.InvalidateConnectionGeometry();
    }

    private static void OnDirectionChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var connection = (BaseConnection)sender;
        var direction = (ConnectionDirection)args.NewValue;
        var coerced = connection.CoerceDirection(direction);
        if (coerced != direction)
            connection.SetValue(DirectionProperty, coerced);
        else
            connection.InvalidateConnectionGeometry();
    }

    protected virtual Orientation CoerceSourceOrientation(Orientation orientation) => orientation;

    protected virtual Orientation CoerceTargetOrientation(Orientation orientation) => orientation;

    protected virtual ConnectionDirection CoerceDirection(ConnectionDirection direction) => direction;

    /// <summary>Rebuilds an existing connection geometry after a property specific to a derived connection changes.</summary>
    protected void InvalidateConnectionGeometry()
    {
        if (_connectionGeometry is not null)
            RebuildGeometry();
    }

    private void RebuildGeometry()
    {
        var (sourceOffset, targetOffset) = GetOffset();
        _pathSource = new Point(Source.X + sourceOffset.X, Source.Y + sourceOffset.Y);
        _pathTarget = new Point(Target.X + targetOffset.X, Target.Y + targetOffset.Y);
        var geometry = DrawLineGeometry(_pathSource, _pathTarget);
        _connectionGeometry = geometry;
        _lineFigureCount = geometry.Figures.Count;

        if (HasArrowSize)
        {
            var (arrowStartOrigin, arrowEndOrigin) = GetArrowOrigins(_pathSource, _pathTarget);
            if (ArrowEnds is ArrowHeadEnds.End or ArrowHeadEnds.Both)
                DrawArrowGeometry(geometry, arrowEndOrigin, _pathTarget, Direction, ArrowShape, TargetOrientation);

            if (ArrowEnds is ArrowHeadEnds.Start or ArrowHeadEnds.Both)
            {
                var reverse = Direction == ConnectionDirection.Forward ? ConnectionDirection.Backward : ConnectionDirection.Forward;
                DrawArrowGeometry(geometry, arrowStartOrigin, _pathSource, reverse, ArrowShape, SourceOrientation);
            }
        }

        _staticFigureCount = geometry.Figures.Count;
        RefreshDirectionalArrows();
        ApplyGeometry(geometry, GetTextCenter(_pathSource, _pathTarget));
    }

    private bool HasArrowSize => ArrowSize.Width != 0 && ArrowSize.Height != 0;

    private void RefreshDirectionalArrows()
    {
        if (_connectionGeometry is not { } geometry)
            return;

        if (HasArrowSize && DirectionalArrowsCount > 0)
        {
            int previousCount = geometry.Figures.Count;
            _nextDirectionalFigure = _staticFigureCount;
            DrawDirectionalArrowsGeometry(geometry, _pathSource, _pathTarget);
            if (geometry.Figures.Count > Math.Max(previousCount, _nextDirectionalFigure))
            {
                // Custom arrow renderers can append figures instead of modifying the preceding ones in place.
                for (int i = previousCount - 1; i >= _nextDirectionalFigure; i--)
                    geometry.Figures.RemoveAt(i);
            }
            else
            {
                TrimFigures(_nextDirectionalFigure);
            }
        }
        else
        {
            TrimFigures(_staticFigureCount);
        }

        if (_path?.Data == geometry)
            UpdateOverlayGeometry(geometry);

        void TrimFigures(int count)
        {
            while (geometry.Figures.Count > count)
                geometry.Figures.RemoveAt(geometry.Figures.Count - 1);
        }
    }

    private partial void ApplyGeometry(PathGeometry geometry, Point textPosition);

    /// <summary>Builds the path in graph coordinates after the endpoint offsets have been applied.</summary>
    protected abstract PathGeometry DrawLineGeometry(Point source, Point target);

    protected virtual void DrawDirectionalArrowsGeometry(PathGeometry geometry, Point source, Point target) { }

    protected virtual (Point Start, Point End) GetArrowOrigins(Point source, Point target) => (target, source);

    protected virtual Point GetTextCenter(Point source, Point target)
    {
        var (start, end) = GetSpacingPoints(source, target);
        return new Point((start.X + end.X) / 2, (start.Y + end.Y) / 2);
    }

    protected double DirectionSign => Direction == ConnectionDirection.Forward ? 1 : -1;

    protected (Point Start, Point End) GetSpacingPoints(Point source, Point target) =>
        (Offset(source, Spacing * DirectionSign, 0, SourceOrientation),
         Offset(target, -Spacing * DirectionSign, 0, TargetOrientation));

    /// <summary>Returns the source and target offsets in graph coordinates.</summary>
    protected virtual (Point SourceOffset, Point TargetOffset) GetOffset()
    {
        var sourceOffsetSize = SourceOrientation == Orientation.Vertical
            ? new Size(SourceOffset.Height, SourceOffset.Width)
            : SourceOffset;
        var targetOffsetSize = TargetOrientation == Orientation.Vertical
            ? new Size(TargetOffset.Height, TargetOffset.Width)
            : TargetOffset;
        double dx = Target.X - Source.X;
        double dy = Target.Y - Source.Y;
        return (GetOffset(SourceOffsetMode, dx, dy, sourceOffsetSize, DirectionSign),
            GetOffset(TargetOffsetMode, -dx, -dy, targetOffsetSize, -DirectionSign));
    }

    private static Point GetOffset(ConnectionOffsetMode mode, double dx, double dy, Size offset, double direction)
    {
        switch (mode)
        {
            case ConnectionOffsetMode.None:
                return default;
            case ConnectionOffsetMode.Static:
                return new Point(offset.Width * direction, offset.Height * direction);
            case ConnectionOffsetMode.Edge:
                return GetEdgeOffset(dx, dy, offset);
            case ConnectionOffsetMode.Circle:
                double length = Math.Sqrt(dx * dx + dy * dy);
                return length == 0 ? default : new Point(dx / length * offset.Width, dy / length * offset.Height);
            case ConnectionOffsetMode.Rectangle:
                if (offset.Width == 0 || offset.Height == 0)
                    return GetEdgeOffset(dx, dy, offset);
                if (dx == 0 && dy == 0)
                    return default;
                double ratio = 1 / Math.Max(Math.Abs(dx) / offset.Width, Math.Abs(dy) / offset.Height);
                return new Point(dx * ratio, dy * ratio);
            default:
                throw new NotImplementedException();
        }
    }

    private static Point GetEdgeOffset(double dx, double dy, Size size) =>
        new(Math.Min(Math.Abs(dx) / 2, size.Width) * Math.Sign(dx),
            Math.Min(Math.Abs(dy) / 2, size.Height) * Math.Sign(dy));

    protected static Point Offset(Point origin, double along, double across, Orientation orientation) =>
        orientation == Orientation.Horizontal
            ? new Point(origin.X + along, origin.Y + across)
            : new Point(origin.X + across, origin.Y + along);

    protected static PathGeometry CreatePath(PathFigure figure)
    {
        var geometry = new PathGeometry { FillRule = FillRule.EvenOdd };
        geometry.Figures.Add(figure);
        return geometry;
    }
}

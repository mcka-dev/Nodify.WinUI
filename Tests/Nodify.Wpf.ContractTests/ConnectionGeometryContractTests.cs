using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Xunit;
using static Nodify.ContractTests.ConnectionGeometryScenario;

namespace Nodify.Wpf.ContractTests;

public sealed class ConnectionGeometryContractTests
{
    [Fact]
    [Trait("Baseline", "Checkout")]
    public Task BackwardCubicUsesBothEndpointOrientations() => StaThread.Run(() =>
    {
        var curve = Configure(new Connection());
        curve.Source = CurveSource.ToWpfPoint();
        curve.Target = CurveTarget.ToWpfPoint();
        curve.Direction = ConnectionDirection.Backward;
        curve.TargetOrientation = Orientation.Vertical;
        var figure = Render(curve).Figures[0];
        Assert.Equal(CurveSource.ToWpfPoint(), figure.StartPoint);
        Assert.Equal(CurveSpacingStart.ToWpfPoint(), Assert.IsType<LineSegment>(figure.Segments[0]).Point);
        var cubic = Assert.IsType<BezierSegment>(figure.Segments[1]);
        Assert.Equal(CurveControl1.ToWpfPoint(), cubic.Point1);
        Assert.Equal(CurveControl2.ToWpfPoint(), cubic.Point2);
        Assert.Equal(CurveSpacingEnd.ToWpfPoint(), cubic.Point3);
        Assert.Equal(CurveTarget.ToWpfPoint(), Assert.IsType<LineSegment>(figure.Segments[2]).Point);
    });

    [Theory]
    [InlineData(ConnectionOffsetMode.None, 4, -40, -20, 60, 30)]
    [InlineData(ConnectionOffsetMode.Static, 4, -44, -32, 66, 50)]
    [InlineData(ConnectionOffsetMode.Edge, 4, -36, -8, 54, 10)]
    public Task StandardOffsetModesSupportVerticalBackwardConnections(ConnectionOffsetMode mode, double cross,
        double sx, double sy, double tx, double ty) => VerifyOffsets(mode, cross, sx, sy, tx, ty);

    [Theory]
    [Trait("Baseline", "Checkout")]
    [InlineData(ConnectionOffsetMode.Circle, 4, -36.422291236, -14.633436854, 54.633436854, 21.05572809)]
    [InlineData(ConnectionOffsetMode.Rectangle, 4, -36, -18, 54, 27)]
    [InlineData(ConnectionOffsetMode.Rectangle, 0, -40, -8, 54, 27)]
    public Task RadialOffsetModesKeepSignsAndZeroSizeFallback(ConnectionOffsetMode mode, double cross,
        double sx, double sy, double tx, double ty) => VerifyOffsets(mode, cross, sx, sy, tx, ty);

    private static Task VerifyOffsets(ConnectionOffsetMode mode, double cross,
        double sx, double sy, double tx, double ty) => StaThread.Run(() =>
    {
        var line = Configure(new LineConnection());
        line.Direction = ConnectionDirection.Backward;
        line.SourceOrientation = line.TargetOrientation = Orientation.Vertical;
        line.SourceOffset = new Size(12, cross);
        line.TargetOffset = new Size(20, 6);
        line.SourceOffsetMode = line.TargetOffsetMode = mode;
        var vertices = LineVertices(Render(line).Figures[0]);
        Assert.Equal(sx, vertices[0].X, 6);
        Assert.Equal(sy, vertices[0].Y, 6);
        Assert.Equal(tx, vertices[^1].X, 6);
        Assert.Equal(ty, vertices[^1].Y, 6);
    });

    [Fact]
    public Task CircuitAngleAndLineRoundingChangeTheActualPath() => StaThread.Run(() =>
    {
        var line = Configure(new LineConnection());
        line.CornerRadius = 5;
        var rounded = Render(line).Figures[0];
        var corners = rounded.Segments.OfType<QuadraticBezierSegment>().ToArray();
        Assert.Equal(2, corners.Length);
        Assert.Equal(new Point(-30, -20), corners[0].Point1);
        Assert.Equal(new Point(50, 30), corners[1].Point1);

        var circuit = Configure(new CircuitConnection());
        Assert.Equal(45, circuit.Angle);
        var circuitVertices = LineVertices(Render(circuit).Figures[0]);
        Assert.Equal(new Point(-30, -20), circuitVertices[1]);
        Assert.Equal(-8, circuitVertices[2].X, 6);
        Assert.Equal(-20, circuitVertices[2].Y);
        Assert.Equal(new Point(42, 30), circuitVertices[3]);
        circuit.Angle = 30;
        var changed = LineVertices(Render(circuit).Figures[0]);
        Assert.Equal(42, changed[2].X);
        Assert.Equal(21.5692193817, changed[2].Y, 6);
    });

    [Fact]
    [Trait("Baseline", "Checkout")]
    public Task CircuitAngleOwnedByCircuit() => StaThread.Run(() =>
        Assert.Equal(typeof(CircuitConnection), CircuitConnection.AngleProperty.OwnerType));

    [Fact]
    public Task StepRoutesPreserveAllConnectorSidePairs() => StaThread.Run(() =>
    {
        var step = Configure(new StepConnection());
        foreach (var route in StepRoutes)
        {
            step.SourcePosition = (ConnectorPosition)route.Source;
            step.TargetPosition = (ConnectorPosition)route.Target;
            Point[] expected = [Source.ToWpfPoint(), route.P0.ToWpfPoint(),
                route.P1.ToWpfPoint(), route.P2.ToWpfPoint(), route.P3.ToWpfPoint(), Target.ToWpfPoint()];
            Assert.Equal(expected, LineVertices(Render(step).Figures[0]));
        }

        step.SourcePosition = ConnectorPosition.Left;
        step.TargetPosition = ConnectorPosition.Top;
        step.SourceOffsetMode = ConnectionOffsetMode.Static;
        Assert.Equal(new Point(-54, -20), Render(step).Figures[0].StartPoint);
    });

    [Theory]
    [InlineData(ArrowHeadShape.Arrowhead, 2)]
    [InlineData(ArrowHeadShape.Rectangle, 4)]
    [InlineData(ArrowHeadShape.Ellipse, 4)]
    public Task EndArrowShapesAndWrappedFlowArePartOfTheGeometry(ArrowHeadShape shape, int segments) => StaThread.Run(() =>
    {
        var line = Configure(new LineConnection());
        line.Source = default;
        line.Target = new Point(100, 0);
        line.ArrowEnds = ArrowHeadEnds.Both;
        line.ArrowShape = shape;
        line.DirectionalArrowsCount = 2;
        line.DirectionalArrowsOffset = -0.5;
        var figures = Render(line).Figures;
        Assert.Equal(5, figures.Count);
        Assert.True(figures[1].IsClosed && figures[2].IsClosed);
        Assert.Equal(segments, SegmentCount(figures[1]));
        Assert.Equal(segments, SegmentCount(figures[2]));
        Assert.Equal(80d / 6 * 5 + 10, figures[3].StartPoint.X, 6);
        Assert.Equal(80d / 6 + 10, figures[4].StartPoint.X, 6);
    });

    [Fact]
    public Task DirectionalArrowAnimationUsesEffectiveOffsetAndRestoresBaseValue() => StaThread.Run(() =>
    {
        using var source = new HwndSource(new HwndSourceParameters("Nodify arrow animation")
        {
            Width = 200, Height = 120, WindowStyle = 0
        });
        var line = Configure(new LineConnection());
        line.DirectionalArrowsCount = 1;
        line.DirectionalArrowsOffset = 0.125;
        source.RootVisual = line;
        line.UpdateLayout();
        line.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
        double initial = line.DirectionalArrowsOffset;
        line.StartAnimation(0.5);
        try
        {
            var frame = new DispatcherFrame();
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(20) };
            int polls = 0;
            timer.Tick += (_, _) => frame.Continue = line.DirectionalArrowsOffset == initial && ++polls < 100;
            timer.Start();
            try
            {
                Dispatcher.PushFrame(frame);
            }
            finally
            {
                timer.Stop();
            }
            Assert.InRange(line.DirectionalArrowsOffset, initial + 0.0001, initial + 1);
        }
        finally
        {
            line.StopAnimation();
        }
        Assert.Equal(initial, line.DirectionalArrowsOffset);
    });

    private static T Configure<T>(T connection) where T : BaseConnection
    {
        connection.Source = Source.ToWpfPoint();
        connection.Target = Target.ToWpfPoint();
        connection.SourceOffsetMode = connection.TargetOffsetMode = ConnectionOffsetMode.None;
        connection.Spacing = 10;
        connection.ArrowEnds = ArrowHeadEnds.None;
        connection.Stretch = Stretch.None;
        if (connection is LineConnection line)
            line.CornerRadius = 0;
        return connection;
    }

    private static PathGeometry Render(BaseConnection connection)
    {
        connection.Measure(new Size(400, 300));
        connection.Arrange(new Rect(0, 0, 400, 300));
        return PathGeometry.CreateFromGeometry(connection.RenderedGeometry);
    }

    private static Point[] LineVertices(PathFigure figure)
    {
        var points = new List<Point> { figure.StartPoint };
        foreach (var segment in figure.Segments)
        {
            switch (segment)
            {
                case LineSegment line:
                    points.Add(line.Point);
                    break;
                case PolyLineSegment line:
                    points.AddRange(line.Points);
                    break;
                default:
                    throw new InvalidOperationException($"Unexpected segment: {segment.GetType()}");
            }
        }
        return points.ToArray();
    }

    private static int SegmentCount(PathFigure figure) => figure.Segments.Sum(segment => segment switch
    {
        PolyLineSegment lines => lines.Points.Count,
        PolyBezierSegment cubics => cubics.Points.Count / 3,
        _ => 1
    });
}

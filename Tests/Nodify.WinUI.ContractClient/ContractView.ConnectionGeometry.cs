using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Nodify;
using Windows.Foundation;
using static Nodify.ContractTests.ConnectionGeometryScenario;

namespace ContractClient;

public sealed partial class ContractView
{
    private async Task VerifyConnectionGeometryAsync()
    {
        var curve = Configure(new Connection());
        curve.Source = ToPoint(CurveSource);
        curve.Target = ToPoint(CurveTarget);
        curve.Direction = ConnectionDirection.Backward;
        curve.TargetOrientation = Orientation.Vertical;
        var curveFigure = curve.ConnectionGeometry.Figures[0];
        Require(curveFigure.StartPoint == ToPoint(CurveSource) &&
            curveFigure.Segments[0] is LineSegment start && start.Point == ToPoint(CurveSpacingStart) &&
            curveFigure.Segments[1] is BezierSegment cubic && cubic.Point1 == ToPoint(CurveControl1) &&
            cubic.Point2 == ToPoint(CurveControl2) && cubic.Point3 == ToPoint(CurveSpacingEnd) &&
            curveFigure.Segments[2] is LineSegment end && end.Point == ToPoint(CurveTarget),
            "The cubic path did not preserve the WPF mixed-orientation endpoints and control points.");

        var line = Configure(new LineConnection());
        line.CornerRadius = 5;
        var corners = line.ConnectionGeometry.Figures[0].Segments.OfType<QuadraticBezierSegment>().ToArray();
        Require(corners.Length == 2 && corners[0].Point1 == new Point(-30, -20) && corners[1].Point1 == new Point(50, 30),
            "The rounded line did not preserve the control points of its corners.");

        var circuit = Configure(new CircuitConnection());
        Require(circuit.Angle == 45, "Circuit angle defaults must stay at 45 degrees.");
        var route = LineVertices(circuit);
        CheckPoint(route[1], -30, -20, "Circuit spacing start");
        CheckPoint(route[2], -8, -20, "45-degree circuit corner");
        CheckPoint(route[3], 42, 30, "Circuit end spacing and arrow clearance");
        circuit.Angle = 30;
        CheckPoint(LineVertices(circuit)[2], 42, 21.5692193817, "30-degree circuit corner");

        var step = Configure(new StepConnection());
        foreach (var side in StepRoutes)
        {
            step.SourcePosition = (ConnectorPosition)side.Source;
            step.TargetPosition = (ConnectorPosition)side.Target;
            Point[] expected = [ToPoint(Source), ToPoint(side.P0), ToPoint(side.P1), ToPoint(side.P2), ToPoint(side.P3), ToPoint(Target)];
            Require(LineVertices(step).SequenceEqual(expected),
                $"Step connector route {step.SourcePosition} to {step.TargetPosition} departed from WPF.");
        }
        step.SourcePosition = ConnectorPosition.Left;
        step.TargetPosition = ConnectorPosition.Top;
        step.SourceOffsetMode = ConnectionOffsetMode.Static;
        Require(step.ConnectionGeometry.Figures[0].StartPoint == new Point(-54, -20),
            "Step source offset did not follow its connector's side.");
        step.SourceOrientation = Orientation.Vertical;
        step.Direction = ConnectionDirection.Backward;
        Require(step.SourceOrientation == Orientation.Horizontal && step.TargetOrientation == Orientation.Vertical &&
            step.Direction == ConnectionDirection.Forward, "Step side coercion did not apply to inherited values.");
        Console.WriteLine("PASS WPF cubic control points, rounded line, circuit angles and all 16 step side pairs");

        line.CornerRadius = 0;
        line.Direction = ConnectionDirection.Backward;
        line.SourceOrientation = line.TargetOrientation = Orientation.Vertical;
        line.SourceOffset = new Size(12, 4);
        line.TargetOffset = new Size(20, 6);
        CheckOffsets(ConnectionOffsetMode.None, -40, -20, 60, 30);
        CheckOffsets(ConnectionOffsetMode.Static, -44, -32, 66, 50);
        CheckOffsets(ConnectionOffsetMode.Edge, -36, -8, 54, 10);
        CheckOffsets(ConnectionOffsetMode.Circle, -36.422291236, -14.633436854, 54.633436854, 21.05572809);
        CheckOffsets(ConnectionOffsetMode.Rectangle, -36, -18, 54, 27);
        line.SourceOffset = new Size(12, 0);
        CheckOffsets(ConnectionOffsetMode.Rectangle, -40, -8, 54, 27);
        line.Target = line.Source;
        line.Spacing = 0;
        line.DirectionalArrowsCount = 2;
        CheckOffsets(ConnectionOffsetMode.Rectangle, -40, -20, -40, -20);
        Require(line.ConnectionGeometry.Figures.Count == 1, "Coincident zero-spacing endpoints produced invalid directional arrows.");
        Console.WriteLine("PASS connection offset modes, backward vertical endpoints, zero-size rectangle and coincident endpoints");

        var arrows = Configure(new LineConnection());
        arrows.Source = default;
        arrows.Target = new Point(100, 0);
        arrows.ArrowEnds = ArrowHeadEnds.Both;
        arrows.DirectionalArrowsCount = 2;
        arrows.DirectionalArrowsOffset = -0.5;
        foreach (var (kind, segmentCount) in new[] { (ArrowHeadShape.Arrowhead, 2), (ArrowHeadShape.Rectangle, 4), (ArrowHeadShape.Ellipse, 4) })
        {
            arrows.ArrowShape = kind;
            var figures = arrows.ConnectionGeometry.Figures;
            Require(arrows.LineFigureCount == 1 && figures.Count == 5 && figures[1].IsClosed && figures[2].IsClosed &&
                figures[1].Segments.Count == segmentCount && figures[2].Segments.Count == segmentCount,
                $"{kind} end arrow figures did not match WPF.");
            CheckPoint(figures[3].StartPoint, 80d / 6 * 5 + 10, 0, "Negative directional offset wrapped forward");
            CheckPoint(figures[4].StartPoint, 80d / 6 + 10, 0, "Second directional arrow uses equal spacing");
        }
        arrows.ArrowEnds = ArrowHeadEnds.Start;
        Require(arrows.ConnectionGeometry.Figures.Count == 4 && arrows.ConnectionGeometry.Figures[1].StartPoint.X < 10,
            "Start-only arrow did not remain at the start.");
        arrows.ArrowEnds = ArrowHeadEnds.None;
        Require(arrows.ConnectionGeometry.Figures.Count == 3, "Disabling end arrowheads hid flow arrows.");

        Host.Children.Add(arrows);
        try
        {
            await WaitForAsync(() => arrows.IsLoaded, "Directional arrow animation surface");
            var geometry = arrows.ConnectionGeometry;
            var first = geometry.Figures[1];
            var initial = first.StartPoint;
            arrows.StartAnimation(0.5);
            await WaitForAsync(() => arrows.DirectionalArrowsOffset != -0.5 && first.StartPoint != initial,
                "Directional arrow animation phase");
            Require(ReferenceEquals(geometry, arrows.ConnectionGeometry) && ReferenceEquals(first, geometry.Figures[1]),
                "Updating the animation phase recreated the entire path.");

            arrows.Target = new Point(150, 0);
            Require(!ReferenceEquals(geometry, arrows.ConnectionGeometry) &&
                LineVertices(arrows)[^1] == arrows.Target, "Changing the route during animation did not redraw the base path.");
            var movingFigure = arrows.ConnectionGeometry.Figures[1];
            var movingPoint = movingFigure.StartPoint;
            await WaitForAsync(() => movingFigure.StartPoint != movingPoint, "Animation after changing geometry");

            arrows.StopAnimation();
            Require(arrows.DirectionalArrowsOffset == -0.5, "Stopping did not restore the authored offset.");
            CheckPoint(movingFigure.StartPoint, 130d / 6 * 5 + 10, 0, "Stopped arrow uses the new path at the authored offset");
            arrows.DirectionalArrowsAnimationDuration = 1;
            arrows.IsAnimatingDirectionalArrows = true;
            await WaitForAsync(() => arrows.DirectionalArrowsOffset != -0.5, "Animation enabled through the dependency property");
            arrows.DirectionalArrowsAnimationDuration = 0.25;
            await WaitForAsync(() => arrows.DirectionalArrowsOffset != -0.5, "Animation restarted with the new duration");
            arrows.IsAnimatingDirectionalArrows = false;
            Require(arrows.DirectionalArrowsOffset == -0.5, "Disabling animation kept its transient offset.");
            arrows.ArrowSize = new Size(0, 8);
            Require(arrows.ConnectionGeometry.Figures.Count == 1, "A zero-size arrow still produced geometry.");
        }
        finally
        {
            arrows.StopAnimation();
            Host.Children.Remove(arrows);
        }
        Console.WriteLine("PASS end arrow shapes, wrapped flow, animation, geometry replacement and offset restoration");

        void CheckOffsets(ConnectionOffsetMode mode, double sx, double sy, double tx, double ty)
        {
            line.SourceOffsetMode = line.TargetOffsetMode = mode;
            var vertices = LineVertices(line);
            CheckPoint(vertices[0], sx, sy, $"{mode} source");
            CheckPoint(vertices[^1], tx, ty, $"{mode} target");
        }
    }

    private static Point[] LineVertices(BaseConnection connection)
    {
        var figure = connection.ConnectionGeometry.Figures[0];
        return new[] { figure.StartPoint }.Concat(figure.Segments.Cast<LineSegment>().Select(segment => segment.Point)).ToArray();
    }

    private static T Configure<T>(T connection) where T : BaseConnection
    {
        connection.Source = ToPoint(Source);
        connection.Target = ToPoint(Target);
        connection.SourceOffsetMode = connection.TargetOffsetMode = ConnectionOffsetMode.None;
        connection.Spacing = 10;
        connection.ArrowEnds = ArrowHeadEnds.None;
        if (connection is LineConnection line)
            line.CornerRadius = 0;
        return connection;
    }
}

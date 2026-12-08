using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Nodify;
using Windows.Foundation;

namespace ScenarioConsumer.WinUI;

public sealed partial class ScenarioConnection : Connection
{
    static ScenarioConnection() => NodifyEditor.CuttingConnectionTypes.Add(typeof(ScenarioConnection));

    protected override PathGeometry DrawLineGeometry(Point source, Point target)
    {
        if (GetCustomHandles(source, target) is not { } handles)
            return base.DrawLineGeometry(source, target);

        return new PathGeometry
        {
            Figures =
            {
                new PathFigure
                {
                    StartPoint = source,
                    IsFilled = false,
                    Segments = { new BezierSegment { Point1 = handles.Outgoing, Point2 = handles.Incoming, Point3 = target } }
                }
            }
        };
    }

    protected override (Point Start, Point End) GetArrowOrigins(Point source, Point target) =>
        GetCustomHandles(source, target) is { } handles
            ? (handles.Outgoing, handles.Incoming)
            : base.GetArrowOrigins(source, target);

    protected override Point GetTextCenter(Point source, Point target) =>
        GetCustomHandles(source, target) is { } handles
            ? InterpolateCubicBezier(source, handles.Outgoing, handles.Incoming, target, 0.5)
            : base.GetTextCenter(source, target);

    private (Point Outgoing, Point Incoming)? GetCustomHandles(Point source, Point target)
    {
        if (Direction == ConnectionDirection.Backward && TargetOrientation == Orientation.Vertical)
        {
            double dx = target.X - source.X;
            double dy = target.Y - source.Y;
            double reach = Math.Clamp(Math.Sqrt(dx * dx + dy * dy) / 2, 32, 160);
            var outgoing = SourceOrientation == Orientation.Vertical
                ? new Point(source.X, source.Y + reach) : new Point(source.X + reach, source.Y);
            return (outgoing, new Point(target.X, target.Y + reach));
        }

        if (SourceOrientation != Orientation.Vertical || TargetOrientation != Orientation.Vertical || source.Y >= target.Y)
            return null;

        double middle = source.Y + (target.Y - source.Y) / 2;
        return (new Point(source.X, middle), new Point(target.X, middle));
    }
}

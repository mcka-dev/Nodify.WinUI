using Nodify;
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ScenarioConsumer.WpfReference;

/// <summary>Draws scenario links with control points that follow the orientation of each port.</summary>
internal sealed class ScenarioConnection : Connection
{
    static ScenarioConnection() => NodifyEditor.CuttingConnectionTypes.Add(typeof(ScenarioConnection));

    // Backward links enter a vertical target from below.
    private bool EntersFromBelow => Direction == ConnectionDirection.Backward &&
        TargetOrientation == Orientation.Vertical;

    private (Point Outgoing, Point Incoming)? GetCustomHandles(Point source, Point target)
    {
        if (EntersFromBelow)
        {
            double reach = Math.Clamp((target - source).Length / 2, 32, 160);
            var outgoing = SourceOrientation == Orientation.Vertical
                ? new Point(source.X, source.Y + reach) : new Point(source.X + reach, source.Y);
            return (outgoing, new(target.X, target.Y + reach));
        }

        if (SourceOrientation != Orientation.Vertical || TargetOrientation != Orientation.Vertical || source.Y >= target.Y)
        {
            return null;
        }

        // Keep links from widely spaced notes inside the vertical gap between the two rows.
        double middle = source.Y + ((target.Y - source.Y) / 2);

        return (new(source.X, middle), new(target.X, middle));
    }

    protected override ((Point ArrowStartSource, Point ArrowStartTarget), (Point ArrowEndSource, Point ArrowEndTarget))
        DrawLineGeometry(StreamGeometryContext context, Point source, Point target)
    {
        if (GetCustomHandles(source, target) is not { } handles)
        {
            return base.DrawLineGeometry(context, source, target);
        }

        var (outgoing, incoming) = handles;
        context.BeginFigure(source, false, false);
        context.BezierTo(outgoing, incoming, target, true, true);

        return ((outgoing, source), (incoming, target));
    }

    protected override Point GetTextPosition(FormattedText text, Point source, Point target)
    {
        if (GetCustomHandles(source, target) is not { } handles)
        {
            return base.GetTextPosition(text, source, target);
        }

        var (outgoing, incoming) = handles;

        return InterpolateCubicBezier(source, outgoing, incoming, target, 0.5) - new Vector(text.Width / 2, text.Height / 2);
    }
}

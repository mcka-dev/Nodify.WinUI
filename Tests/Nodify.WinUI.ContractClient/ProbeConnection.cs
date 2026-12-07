using Microsoft.UI.Xaml.Media;
using Nodify.ContractTests;
using Windows.Foundation;

namespace ContractClient;

public sealed class ProbeConnection : Nodify.Connection
{
    protected override PathGeometry DrawLineGeometry(Point source, Point target)
    {
        var figure = new PathFigure { StartPoint = source, IsFilled = false };
        figure.Segments.Add(new BezierSegment
        {
            Point1 = new Point(source.X, source.Y + ContractScenario.CurveControl1.Y),
            Point2 = new Point(target.X, target.Y + ContractScenario.CurveControl2.Y),
            Point3 = target
        });
        var geometry = new PathGeometry();
        geometry.Figures.Add(figure);
        return geometry;
    }
}

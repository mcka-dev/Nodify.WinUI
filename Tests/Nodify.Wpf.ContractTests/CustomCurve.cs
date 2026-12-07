using System.Windows;
using System.Windows.Media;
using Nodify.ContractTests;

namespace Nodify.Wpf.ContractTests;

internal sealed class CustomCurve : Connection
{
    protected override ((Point ArrowStartSource, Point ArrowStartTarget), (Point ArrowEndSource, Point ArrowEndTarget))
        DrawLineGeometry(StreamGeometryContext context, Point source, Point target)
    {
        var firstControl = source + (ContractScenario.CurveControl1.ToWpfPoint() - ContractScenario.CurveStart.ToWpfPoint());
        var lastControl = target + (ContractScenario.CurveControl2.ToWpfPoint() - ContractScenario.CurveEnd.ToWpfPoint());
        context.BeginFigure(source, false, false);
        context.BezierTo(firstControl, lastControl, target, true, true);
        return ((firstControl, source), (lastControl, target));
    }
}

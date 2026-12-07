namespace Nodify.ContractTests;

internal static class ContractScenario
{
    public static readonly (double X, double Y) ModelLocation = (24, -16);
    public static readonly (double X, double Y) EditedLocation = (80, 32);

    public static readonly (double X, double Y) CurveStart = (0, 0);
    public static readonly (double X, double Y) CurveControl1 = (0, 80);
    public static readonly (double X, double Y) CurveControl2 = (120, 80);
    public static readonly (double X, double Y) CurveEnd = (120, 0);
    public static readonly (double X, double Y) CurveOnStroke = (60, 60);
    public static readonly (double X, double Y) CurveOffStroke = (60, 0);
}

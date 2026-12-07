namespace Nodify.ContractTests;

internal static class ViewportScenario
{
    public const double EditorWidth = 200;
    public const double EditorHeight = 120;
    public const double ZoomFactor = 3;
    public const double FirstNodeWidth = 40;
    public const double FirstNodeHeight = 20;
    public const double SecondNodeWidth = 32;
    public const double SecondNodeHeight = 28;

    public static readonly (double X, double Y) FirstNodeLocation = (-100, -60);
    public static readonly (double X, double Y) SecondNodeLocation = (400, 260);
    public static readonly (double X, double Y) InitialLocation = (-80, -40);
    public static readonly (double X, double Y) Anchor = (40, 20);
    public static readonly (double X, double Y) AnchorOnScreen = (120, 60);
    public static readonly (double X, double Y) ZoomedLocation = (-20, -10);
    public static readonly (double X, double Y) PanDelta = (13, -7);
    public static readonly (double X, double Y) PannedLocation = (-33, -3);
}

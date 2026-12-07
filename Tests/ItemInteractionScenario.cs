namespace Nodify.ContractTests;

internal static class ItemInteractionScenario
{
    public const double NodeSize = 10;
    public const uint GridSize = 10;
    public static readonly (double X, double Y)[] Origins = [(13, 12), (41, 18), (74, 14)];
    public static readonly (double X, double Y) MarqueeStart = (52, 30);
    public static readonly (double X, double Y) MarqueeEnd = (20, 10);
    public static readonly (double X, double Y)[] DragUpdates = [(6, -3), (7, -9)];
    public static readonly (double X, double Y)[] Committed = [(20, 0), (50, 0), (74, 14)];
}

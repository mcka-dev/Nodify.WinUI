namespace Nodify.ContractTests;

internal static class PushScenario
{
    public const uint GridSize = 10;
    public static readonly (double X, double Y) Start = (10, 20);
    public static readonly (double X, double Y)[] Origins = [(-20, -10), (10, 20), (30, 40), (50, 60)];
    public static readonly (double X, double Y)[] Updates = [(16, 26), (-36, -56), (43, 67)];
    public static readonly (double X, double Y) ViewportAfterPan = (-30, 25);
    public static readonly (double X, double Y)[] HorizontalCommit = [(-20, -10), (30, 20), (30, 40), (70, 60)];
    public static readonly (double X, double Y)[] VerticalCommit = [(-20, -10), (10, 50), (30, 40), (50, 90)];
}

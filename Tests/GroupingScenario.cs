namespace Nodify.ContractTests;

internal static class GroupingScenario
{
    public static readonly (double X, double Y)[] Origins =
        [(-20, 0), (0, 40), (40, 60), (92, 64), (172, 80), (220, 44)];
    public static readonly (double Width, double Height)[] Sizes =
        [(200, 120), (160, 60), (20, 20), (20, 20), (20, 20), (20, 20)];
    public static readonly (double X, double Y) Delta = (20, 16);
}

namespace Nodify.ContractTests;

internal static class AlignmentScenario
{
    public static readonly (double X, double Y)[] Origins = [(-24, -12), (20, 12), (-8, 32)];
    public static readonly (double Width, double Height)[] Sizes = [(16, 8), (32, 24), (24, 16)];

    // Enum order in the published Nodify API, followed by expected locations for the two selected nodes.
    public static readonly (string Name, (double X, double Y)[] Selection, (double X, double Y)[] Relative)[] Cases =
    [
        ("Top", [(-24, -12), (20, -12)], [(-24, 32), (20, 32)]),
        ("Left", [(-24, -12), (-24, 12)], [(-8, -12), (-8, 12)]),
        ("Bottom", [(-24, 28), (20, 12)], [(-24, 40), (20, 24)]),
        ("Right", [(36, -12), (20, 12)], [(0, -12), (-16, 12)]),
        ("Middle", [(-24, 4), (20, -4)], [(-24, 36), (20, 28)]),
        ("Center", [(2, -12), (-6, 12)], [(-4, -12), (-12, 12)])
    ];
}

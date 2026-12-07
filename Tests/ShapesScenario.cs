namespace Nodify.ContractTests;

internal static class ShapesScenario
{
    internal static readonly (double X, double Y) Start = (400, 300);
    internal static readonly (double X, double Y) End = (280, 220);
    internal static readonly (double X, double Y) Resize = (27, 22);
    internal static readonly (double X, double Y) Move = (30, -15);
    internal static readonly (double X, double Y, double Width, double Height) Drawn = (280, 220, 120, 80);
    internal static readonly (double X, double Y, double Width, double Height) Resized = (280, 220, 145, 100);
    internal static readonly (double X, double Y, double Width, double Height) Moved = (310, 205, 145, 100);
}

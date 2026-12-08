using System.Globalization;

namespace ScenarioConsumer;

internal static class ScenarioCases
{
    internal const double CardWidth = 256;
    internal const double CardHeight = 152;
    internal const int Threshold = 96;
    internal const double ScenarioMinimumZoom = 0.02;
    internal const string Link = "scenario-link";

    internal static (double X, double Y) CardPosition(int index) => index switch
    {
        0 => (24, 28),
        1 => (340, 28),
        _ => (6000 + index * 300, 240)
    };

    internal static readonly CurveCase[] Curves =
    [
        new("below.horizontal", false, true, true, 20, 50, 100, 50),
        new("below.vertical", true, true, true, 20, 50, 100, 50),
        new("below.minimum", false, true, true, 20, 50, 24, 50),
        new("below.maximum", false, true, true, 20, 50, 420, 50),
        new("vertical.forward", true, true, false, 40, 40, 160, 160),
        new("vertical.fallback", true, true, false, 160, 160, 40, 40),
        new("mixed.fallback", false, true, false, 20, 50, 100, 95)
    ];

    internal static void Record(string name, bool value) =>
        Console.WriteLine($"SCENARIO {name}={value.ToString().ToLowerInvariant()}");

    internal static void Record(string name, params double[] values) =>
        Console.WriteLine($"SCENARIO {name}={string.Join(",", values.Select(value =>
            Math.Round(value, 3).ToString("0.###", CultureInfo.InvariantCulture)))}");

    internal static void Require(bool condition, string description)
    {
        if (!condition)
            throw new InvalidOperationException(description);
    }
}

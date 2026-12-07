namespace Nodify.ContractTests;

internal static class ConnectionGeometryScenario
{
    internal static readonly (double X, double Y) Source = (-40, -20);
    internal static readonly (double X, double Y) Target = (60, 30);

    internal static readonly (double X, double Y) CurveSource = (-70, -40);
    internal static readonly (double X, double Y) CurveTarget = (90, 60);
    internal static readonly (double X, double Y) CurveSpacingStart = (-80, -40);
    internal static readonly (double X, double Y) CurveControl1 = (-130, -40);
    internal static readonly (double X, double Y) CurveControl2 = (90, 120);
    internal static readonly (double X, double Y) CurveSpacingEnd = (90, 70);

    // ConnectorPosition order: Top, Left, Bottom, Right.
    internal static readonly (int Source, int Target, (double X, double Y) P0, (double X, double Y) P1,
        (double X, double Y) P2, (double X, double Y) P3)[] StepRoutes =
    [
        (0, 0, (-40, -30), (60, -30), (60, -30), (60, 20)),
        (0, 1, (-40, -30), (50, -30), (50, -30), (50, 30)),
        (0, 2, (-40, -30), (10, -30), (10, 40), (60, 40)),
        (0, 3, (-40, -30), (70, -30), (70, -30), (70, 30)),
        (1, 0, (-50, -20), (-50, 20), (-50, 20), (60, 20)),
        (1, 1, (-50, -20), (-50, 30), (-50, 30), (50, 30)),
        (1, 2, (-50, -20), (-50, 40), (-50, 40), (60, 40)),
        (1, 3, (-50, -20), (-50, 5), (70, 5), (70, 30)),
        (2, 0, (-40, -10), (-40, 5), (60, 5), (60, 20)),
        (2, 1, (-40, -10), (-40, 30), (-40, 30), (50, 30)),
        (2, 2, (-40, -10), (-40, 40), (-40, 40), (60, 40)),
        (2, 3, (-40, -10), (70, -10), (70, -10), (70, 30)),
        (3, 0, (-30, -20), (60, -20), (60, -20), (60, 20)),
        (3, 1, (-30, -20), (10, -20), (10, 30), (50, 30)),
        (3, 2, (-30, -20), (-30, 40), (-30, 40), (60, 40)),
        (3, 3, (-30, -20), (70, -20), (70, -20), (70, 30)),
    ];
}

namespace ScenarioConsumer;

internal readonly record struct CurveCase(string Name, bool VerticalSource, bool VerticalTarget, bool Backward,
    double SourceX, double SourceY, double TargetX, double TargetY);

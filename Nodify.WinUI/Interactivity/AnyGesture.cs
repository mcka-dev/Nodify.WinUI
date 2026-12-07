namespace Nodify.Interactivity;

public class AnyGesture(params InputGesture[] gestures) : MultiGesture(Match.Any, gestures);

namespace Nodify.Interactivity;

public class AllGestures(params InputGesture[] gestures) : MultiGesture(Match.All, gestures);

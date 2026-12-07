namespace Nodify.Wpf.ContractTests;

internal sealed class StateNodeInputProbe : StateNode
{
    internal StateNodeInputProbe(object content, List<string> trace)
    {
        Content = content;
        InputProcessor.AddHandler(new TraceInputState("connector", trace) { ProcessHandledEvents = true });
    }
}

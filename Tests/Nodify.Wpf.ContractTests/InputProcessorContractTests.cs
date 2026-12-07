using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Nodify.Interactivity;
using Xunit;

namespace Nodify.Wpf.ContractTests;

public sealed class InputProcessorContractTests
{
    [Fact]
    public Task HandlerOrderAndCaptureAreReevaluatedForEachEvent() => StaThread.Run(() =>
    {
        var trace = new List<string>();
        var processor = new InputProcessor();
        processor.AddHandler(new TraceInputState("first", trace) { Handle = true, RequiresInputCapture = true });
        processor.AddHandler(new TraceInputState("bypassed", trace) { RequiresInputCapture = true });
        processor.AddHandler(new TraceInputState("observer", trace) { ProcessHandledEvents = true });
        var move = Move();
        processor.ProcessEvent(move);
        Assert.Equal(["first/MouseMove", "observer/MouseMove"], trace);
        Assert.True(move.Handled);
        Assert.True(processor.RequiresInputCapture);
        trace.Clear();
        processor.ProcessEvent(move);
        Assert.Equal(["observer/MouseMove"], trace);
        Assert.False(processor.RequiresInputCapture);
        processor.RemoveHandlers<TraceInputState>();
        trace.Clear();
        processor.ProcessEvent(Move());
        Assert.Empty(trace);
    });

    [Fact]
    public Task LosingCaptureDispatchesToTopThenUnwindsThroughPreviousStates() => StaThread.Run(() =>
    {
        var trace = new List<string>();
        var stack = new InputElementStateStack<Border>(new Border());
        var idle = new TraceInputState("idle", trace);
        var drag = new TraceInputState("drag", trace) { RequiresInputCapture = true };
        var pan = new TraceInputState("pan", trace) { RequiresInputCapture = true, ProcessHandledEvents = true };
        stack.PushState(idle);
        stack.PushState(drag);
        stack.PushState(pan);
        Assert.True(stack.RequiresInputCapture);
        Assert.True(stack.ProcessHandledEvents);
        var loss = new MouseEventArgs(Mouse.PrimaryDevice, Environment.TickCount) { RoutedEvent = UIElement.LostMouseCaptureEvent };
        stack.HandleEvent(loss);
        stack.PopState();
        Assert.Same(idle, stack.State);
        Assert.False(stack.RequiresInputCapture);
        Assert.Equal(["idle/enter/", "drag/enter/idle", "pan/enter/drag", "pan/LostMouseCapture",
            "pan/exit", "drag/enter/pan", "drag/exit", "idle/enter/drag"], trace);
    });

    [Fact]
    public Task SharedFactoryReplacementsApplyOnlyToNewProcessors() => StaThread.Run(() =>
    {
        var trace = new List<string>();
        var element = new Border();
        try
        {
            InputProcessor.Shared<Border>.RegisterHandlerFactory(_ => new TraceInputState("original", trace));
            var before = new InputProcessor.Shared<Border>(element);
            Assert.Throws<InvalidOperationException>(() =>
                InputProcessor.Shared<Border>.RegisterHandlerFactory(_ => new TraceInputState("duplicate", trace)));
            InputProcessor.Shared<Border>.ReplaceHandlerFactory(_ => new TraceInputState("replacement", trace));
            var after = new InputProcessor.Shared<Border>(element);
            InputProcessor.Shared<Border>.RemoveHandlerFactory<TraceInputState>();
            before.ProcessEvent(Move());
            after.ProcessEvent(Move());
            new InputProcessor.Shared<Border>(element).ProcessEvent(Move());
            Assert.Equal(["original/MouseMove", "replacement/MouseMove"], trace);
        }
        finally
        {
            InputProcessor.Shared<Border>.RemoveHandlerFactory<TraceInputState>();
        }
    });

    private static MouseEventArgs Move() => new(Mouse.PrimaryDevice, Environment.TickCount) { RoutedEvent = UIElement.MouseMoveEvent };
}

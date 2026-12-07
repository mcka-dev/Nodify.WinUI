using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using Nodify.ContractTests;
using Nodify.StateMachine;
using Xunit;

namespace Nodify.Wpf.ContractTests;

[Collection<WpfApplicationCollection>]
public sealed class StateMachineContractTests(WpfApplicationFixture application)
{
    [Fact]
    public async Task StopTokenCancelsBothDebugDelaysBeforeActionOrConditionCompletes()
    {
        var board = new Blackboard();
        var key = new BlackboardKey("Delay", BlackboardKeyType.Integer);
        board[key] = 1000;
        board[DebugBlackboardDecorator.StateDelayKey] = 60_000;
        board[DebugBlackboardDecorator.TransitionDelayKey] = 60_000;
        using var stop = new CancellationTokenSource();
        var from = Guid.NewGuid();
        var to = Guid.NewGuid();
        var action = new SetKeyValueAction { Key = new BlackboardProperty(key), Value = new BlackboardProperty(100) };
        var state = new DebugStateDecorator(new State(from, Array.Empty<Transition>(), action), stop.Token);
        var edge = new DebugTransitionDecorator(new Transition(from, to), stop.Token);
        var activation = state.Activate(board);
        var condition = edge.CanActivate(board);
        stop.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => activation);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => condition);
        Assert.Equal(1000, board.GetValue<int>(key));
    }

    [Fact]
    public Task StarterGraphKeepsExecutionOrderTypedBlackboardAndActivePath() => application.RunAsync(async () =>
    {
        var graph = new StateMachineViewModel();
        var states = graph.States.ToDictionary(state => state, state => new StateNode { DataContext = state });
        var highlight = Brushes.Goldenrod;
        var nodeStyle = new Style(typeof(StateNode));
        nodeStyle.Setters.Add(new Setter(StateNode.BorderBrushProperty, Brushes.Gray));
        var activeNode = new DataTrigger { Binding = new Binding(nameof(StateViewModel.IsActive)), Value = true };
        activeNode.Setters.Add(new Setter(StateNode.BorderBrushProperty, highlight));
        nodeStyle.Triggers.Add(activeNode);
        foreach (var node in states.Values)
            node.Style = nodeStyle;

        var edgeStyle = new Style(typeof(LineConnection));
        edgeStyle.Setters.Add(new Setter(BaseConnection.StrokeThicknessProperty, 3d));
        var activeEdge = new DataTrigger { Binding = new Binding(nameof(TransitionViewModel.IsActive)), Value = true };
        activeEdge.Setters.Add(new Setter(BaseConnection.StrokeThicknessProperty, 6d));
        activeEdge.Setters.Add(new Setter(BaseConnection.StrokeProperty, highlight));
        edgeStyle.Triggers.Add(activeEdge);
        var edges = new Dictionary<TransitionViewModel, LineConnection>();

        await StateMachineScenario.VerifyAsync(graph, pause =>
        {
            var command = pause ? graph.PauseCommand : graph.RunCommand;
            Assert.True(command.CanExecute(null));
            command.Execute(null);
            return Task.CompletedTask;
        }, (expectedState, expectedEdge) =>
        {
            foreach (var edge in graph.Transitions)
                if (!edges.ContainsKey(edge))
                    edges.Add(edge, new LineConnection { DataContext = edge, Style = edgeStyle });
            foreach (var pair in states)
                Assert.Equal(pair.Key == expectedState, pair.Value.BorderBrush == highlight);
            foreach (var pair in edges)
            {
                Assert.Equal(pair.Key == expectedEdge ? 6d : 3d, pair.Value.StrokeThickness);
                Assert.Equal(pair.Key == expectedEdge, pair.Value.Stroke == highlight);
            }
        });
    });
}

using Nodify.StateMachine;

namespace Nodify.ContractTests;

internal static class StateMachineScenario
{
    internal static async Task VerifyAsync(StateMachineViewModel graph, Func<bool, Task> invoke,
        Action<StateViewModel?, TransitionViewModel?> verifyHighlight)
    {
        var runner = graph.Runner;
        var board = graph.Blackboard.Keys;
        var current = board.Single(key => key.Name == "Current Delay");
        var original = board.Single(key => key.Name == "Original Delay");
        var welcome = board.Single(key => key.Name == "Welcome");
        var fast = AddKey("Fast delay applied", BlackboardKeyType.Boolean, false);
        var slow = AddKey("Original delay applied", BlackboardKeyType.Boolean, false);
        var scale = AddKey("Scale", BlackboardKeyType.Double, 1.5d);
        var metadata = new object();
        var info = AddKey("Metadata", BlackboardKeyType.Object, metadata);
        var expectedNames = new[] { "Current Delay", "Original Delay", "Welcome", fast.Name, slow.Name, scale.Name, info.Name };
        var edges = graph.Transitions.ToArray();
        var states = graph.States.ToArray();
        states[2].Action!.Output.Single().Value = fast;
        states[4].Action!.Output.Single().Value = slow;

        var rejected = new TransitionViewModel
        {
            Source = states[0],
            Target = states[3],
            ConditionReference = graph.Blackboard.Conditions.Single(item => item.Type == typeof(HasValueCondition))
        };
        var rejectedKey = rejected.Condition!.Input.Single();
        rejectedKey.Value = new BlackboardKeyViewModel { Name = "Missing key", Type = BlackboardKeyType.Object };
        graph.Transitions.Insert(0, rejected);

        var trace = new List<string>();
        var modes = new List<MachineState>();
        foreach (var edge in graph.Transitions)
            edge.PropertyChanged += (_, args) =>
            {
                if (args.PropertyName == nameof(TransitionViewModel.IsActive) && edge.IsActive)
                    trace.Add($"{edge.Source.Name} → {edge.Target.Name}");
            };
        foreach (var key in new[] { current, fast, slow })
            key.PropertyChanged += (_, args) =>
            {
                if (args.PropertyName == nameof(BlackboardKeyViewModel.Value) && runner.State != MachineState.Stopped &&
                    graph.States.Any(state => state.IsActive))
                    trace.Add($"{key.Name} = {key.Value}");
            };
        runner.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(runner.State))
                modes.Add(runner.State);
        };

        var cycle = new[]
        {
            "Enter → Set delay value",
            "Current Delay = 100",
            "Set delay value → Set new delay",
            "Fast delay applied = True",
            "Set new delay → Reset delay",
            "Current Delay = 1000",
            "Reset delay → Set original delay",
            "Original delay applied = True",
            "Set original delay → Set delay value",
            "Current Delay = 100"
        };
        try
        {
            VerifyBoard(1000, false, false);
            verifyHighlight(null, null);
            Require(!graph.PauseCommand.CanExecute(null), "Pause must be disabled before Run.");
            await invoke(false);
            await WaitForAsync(() => runner.NodesVisited == 5, "Start and first complete cycle");
            VerifyBoard(1000, true, true);
            await invoke(true);
            Require(runner.State == MachineState.Paused && graph.IsPaused && !graph.CanEdit, "Pause must publish the paused state.");
            var beforePause = runner.NodesVisited;
            await WaitForAsync(() => Equals(current.Value, 100), "Current action completes at the pause boundary");
            await Task.Delay(150);
            Require(runner.NodesVisited == beforePause, "A paused runner entered another state.");
            Require(trace.SequenceEqual(cycle), $"Unexpected transition/action order: {string.Join(" | ", trace)}");
            VerifyBoard(100, true, true);
            verifyHighlight(states[1], edges[4]);

            await invoke(true);
            await WaitForAsync(() => runner.NodesVisited == 6, "Unpause enters the next state");
            Require(runner.State == MachineState.Running && !graph.IsPaused, "Unpause must resume the same run.");
            verifyHighlight(states[2], edges[1]);
            await invoke(false);
            Require(runner.State == MachineState.Stopped && graph.CanEdit, "Stop must publish the stopped state.");
            VerifyBoard(1000, false, false);
            verifyHighlight(null, null);
            Require(modes.SequenceEqual(new[] { MachineState.Running, MachineState.Paused, MachineState.Running, MachineState.Stopped }),
                "The first run did not publish the four expected machine states.");

            trace.Clear();
            await invoke(false);
            Require(runner.NodesVisited == 1, "Restart must enter the first state and reset the visit count.");
            await WaitForAsync(() => runner.NodesVisited == 5, "Restart repeats the first cycle");
            Require(trace.SequenceEqual(cycle.Take(cycle.Length - 1)), "Restart changed the route or action order.");
            VerifyBoard(1000, true, true);
            verifyHighlight(states[1], edges[4]);
            await invoke(true);
            await invoke(false);
            await Task.Delay(1100);
            Require(runner.State == MachineState.Stopped && runner.NodesVisited == 5 && runner.ErrorMessage == null,
                "Stopping while paused must release the run without executing another transition.");
            VerifyBoard(1000, false, false);
            verifyHighlight(null, null);
            Require(!graph.PauseCommand.CanExecute(null), "Pause must be disabled after Stop.");
        }
        finally
        {
            runner.Stop();
        }

        BlackboardKeyViewModel AddKey(string name, BlackboardKeyType type, object value)
        {
            var key = new BlackboardKeyViewModel { Name = name, Type = type, Value = value };
            board.Add(key);
            return key;
        }

        void VerifyBoard(int delay, bool fastApplied, bool slowApplied)
        {
            Require(board.Select(key => key.Name).SequenceEqual(expectedNames), "The blackboard key set or order changed.");
            VerifyKey(current, BlackboardKeyType.Integer, delay);
            VerifyKey(original, BlackboardKeyType.Integer, 1000);
            VerifyKey(welcome, BlackboardKeyType.String, "Current Delay");
            VerifyKey(fast, BlackboardKeyType.Boolean, fastApplied);
            VerifyKey(slow, BlackboardKeyType.Boolean, slowApplied);
            VerifyKey(scale, BlackboardKeyType.Double, 1.5d);
            VerifyKey(info, BlackboardKeyType.Object, metadata);
        }
    }

    private static void VerifyKey(BlackboardKeyViewModel key, BlackboardKeyType type, object value)
    {
        Require(key.Type == type && key.Value?.GetType() == value.GetType() && Equals(key.Value, value),
            $"Expected {key.Name} = {value} ({type}/{value.GetType().Name}); found {key.Value} ({key.Type}/{key.Value?.GetType().Name}).");
    }

    private static async Task WaitForAsync(Func<bool> ready, string phase)
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        while (!ready())
        {
            if (watch.Elapsed > TimeSpan.FromSeconds(8))
                throw new TimeoutException(phase);
            await Task.Delay(15);
        }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}

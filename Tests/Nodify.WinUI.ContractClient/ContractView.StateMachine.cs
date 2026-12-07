using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Nodify;
using Nodify.ContractTests;
using Nodify.StateMachine;
using Nodify.StateMachine.WinUI;
using Windows.Foundation;

namespace ContractClient;

public sealed partial class ContractView
{
    internal static async Task VerifyStateMachineAsync(Window window, StateMachineWorkspace workspace, bool nativeInput)
    {
        var graph = workspace.Model;
        var editor = workspace.GraphEditor;
        var run = FindVisual<Button>(workspace, button => button.Name == "RunButton");
        var pause = FindVisual<Button>(workspace, button => button.Name == "PauseButton");
        var status = FindVisual<TextBlock>(workspace, text => text.Name == "MachineStatus");
        var keys = FindVisual<ListView>(workspace, list => list.Name == "Keys");
        var delay = graph.Blackboard.Keys.Single(key => key.Name == "Current Delay");
        var activeBrush = (SolidColorBrush)workspace.Resources["ActivePathBrush"];
        var idleBrush = (SolidColorBrush)workspace.Resources["IdlePathBrush"];
        await WaitForAsync(() => graph.States.All(state => FindNode(state) is { IsLoaded: true, ActualWidth: > 0 }) &&
            graph.Transitions.All(edge => FindEdge(edge) is { IsLoaded: true, ConnectionGeometry: not null }) &&
            keys.ContainerFromItem(delay) is ListViewItem { IsLoaded: true },
            "The WinUI StateMachine starter graph must be rendered");
        Require(Equals(run.Content, "Run") && Equals(pause.Content, "Pause") && !pause.IsEnabled, "The stopped toolbar is incorrect.");
        await StateMachineScenario.VerifyAsync(graph, Invoke, VerifyHighlight);
        Console.WriteLine("PASS StateMachine: typed blackboard, rejected branch, ordered transitions and actions");
        Console.WriteLine("PASS StateMachine: Run, Pause/Resume, Stop, restart and active node and path visuals");
        return;

        async Task Invoke(bool isPause)
        {
            var button = isPause ? pause : run;
            var previous = graph.Runner.State;
            Require(button.IsEnabled, $"The {button.Content} button must be enabled.");
            if (nativeInput)
                await NativePointer.ClickButtonAsync(window,
                    NativePointer.ToScreen(window, button, new Point(button.ActualWidth / 2, button.ActualHeight / 2)),
                    $"{button.Content} at visit {graph.Runner.NodesVisited}",
                    () => graph.Runner.State != previous);
            else
                ((IInvokeProvider)new ButtonAutomationPeer(button).GetPattern(PatternInterface.Invoke)).Invoke();

            await WaitForAsync(() => graph.Runner.State != previous &&
                status.Text == graph.Runner.State.ToString() &&
                Equals(run.Content, StateMachineWorkspace.RunLabel(graph.Runner.State)) &&
                Equals(pause.Content, StateMachineWorkspace.PauseLabel(graph.Runner.State)),
                "The run command must change the state, status and command labels");
        }

        void VerifyHighlight(StateViewModel? selectedState, TransitionViewModel? selectedEdge)
        {
            var delayRow = (ListViewItem)keys.ContainerFromItem(delay);
            var displayedValue = FindVisual<TextBox>(delayRow, box => AutomationProperties.GetName(box) == "Key value");
            var displayedType = FindVisual<ComboBox>(delayRow, box => AutomationProperties.GetName(box) == "Key type");
            Require(displayedValue.Text == delay.Value?.ToString() && Equals(displayedType.SelectedItem, delay.Type) &&
                keys.IsEnabled == graph.CanEdit, $"The rendered blackboard row disagrees with the model: {displayedValue.Text}/{displayedType.SelectedItem}.");
            foreach (var state in graph.States)
            {
                var node = FindNode(state);
                var expected = state == selectedState ? activeBrush.Color : idleBrush.Color;
                var border = node == null ? null : FindVisualOrNull<Border>(node, element => element.Name == "PART_Connector");
                Require(border?.Background is SolidColorBrush brush && brush.Color == expected,
                    $"The rendered node border disagrees with the active path at {state.Name}.");
            }
            foreach (var edge in graph.Transitions)
            {
                var line = FindEdge(edge);
                if (line == null && edge != selectedEdge && !edge.IsActive)
                    continue;
                var expected = edge == selectedEdge ? activeBrush.Color : idleBrush.Color;
                Require(line?.Stroke is SolidColorBrush brush && brush.Color == expected &&
                    line.StrokeThickness == (edge == selectedEdge ? 6 : 3),
                    $"The rendered transition {edge.Source.Name} → {edge.Target.Name} has incorrect highlighting.");
            }
        }

        StateNode? FindNode(StateViewModel state) =>
            FindVisualOrNull<StateNode>(editor, element => ReferenceEquals(element.DataContext, state));

        LineConnection? FindEdge(TransitionViewModel edge) =>
            FindVisualOrNull<LineConnection>(editor, element => ReferenceEquals(element.DataContext, edge));
    }
}

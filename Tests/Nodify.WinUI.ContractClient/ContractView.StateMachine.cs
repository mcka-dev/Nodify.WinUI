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
using Windows.Win32.UI.Input.KeyboardAndMouse;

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
        var activeColor = Windows.UI.Color.FromArgb(255, 141, 210, 138);
        var idleBrush = (SolidColorBrush)workspace.Resources["IdlePathBrush"];
        await WaitForAsync(() => graph.States.All(state => FindNode(state) is { IsLoaded: true, ActualWidth: > 0 }) &&
            graph.Transitions.All(edge => FindEdge(edge) is { IsLoaded: true, ConnectionGeometry: not null }) &&
            keys.ContainerFromItem(delay) is ListViewItem { IsLoaded: true },
            "The WinUI StateMachine starter graph must be rendered");
        Require(Equals(run.Content, "Run") && Equals(pause.Content, "Pause") && !pause.IsEnabled, "The stopped toolbar is incorrect.");
        await StateMachineScenario.VerifyAsync(graph, Invoke, VerifyHighlight);
        Console.WriteLine("PASS StateMachine: typed blackboard, rejected branch, ordered transitions and actions");
        Console.WriteLine("PASS StateMachine: Run, Pause/Resume, Stop, restart and active node and path visuals");
        if (nativeInput)
        {
            var position = NativePointer.ToScreen(window, editor, new Point(Math.Min(500, editor.ActualWidth - 128), 68));
            editor.Focus(FocusState.Programmatic);
            int count = graph.States.Count;
            await NativePointer.PressKeyAsync(window, position, VIRTUAL_KEY.VK_A, VIRTUAL_KEY.VK_SHIFT,
                () => graph.States.Count == count + 1, "Shift+A adds a state");
            var added = graph.States[^1];
            await WaitForAsync(() => FindNode(added) is { IsLoaded: true, ActualWidth: > 0 }, "Added state on canvas");
            var node = FindNode(added)!;
            var source = graph.States[0];
            var sourceNode = FindNode(source)!;
            var oldTransitions = graph.Transitions.ToArray();
            await NativePointer.ClickAsync(window, NativePointer.ToScreen(window, sourceNode, new Point(2, sourceNode.ActualHeight / 2)),
                false, false, () => sourceNode.IsPendingConnection);
            var targetPoint = NativePointer.ToScreen(window, node, new Point(2, node.ActualHeight / 2));
            await NativePointer.ClickAsync(window, targetPoint, false, false,
                () => !sourceNode.IsPendingConnection && graph.Transitions.Count == oldTransitions.Length + 1);
            var transition = graph.Transitions.Single(edge => edge.Source == source && edge.Target == added);
            await WaitForAsync(() => FindEdge(transition) is { ConnectionGeometry: not null }, "New transition geometry");
            var line = FindEdge(transition)!;
            var mid = new Point((line.Source.X + line.Target.X) / 2, (line.Source.Y + line.Target.Y) / 2);
            var panel = (FrameworkElement)editor.ItemsPanelRoot;
            await NativePointer.CutAsync(window, NativePointer.ToScreen(window, panel, new Point(mid.X, mid.Y - 12)),
                NativePointer.ToScreen(window, panel, new Point(mid.X, mid.Y + 12)), () => editor.IsCutting,
                () => CuttingLine.GetIsOverElement(line));
            Require(graph.Transitions.SequenceEqual(oldTransitions), "Cut only the newly added state transition.");
            await NativePointer.ClickAsync(window, NativePointer.ToScreen(window, node, new Point(node.ActualWidth / 2, node.ActualHeight / 2)),
                false, false, () => graph.SelectedStates.Contains(added));
            await NativePointer.PressKeyAsync(window, position, VIRTUAL_KEY.VK_DELETE, null,
                () => !graph.States.Contains(added) && graph.States.Count == count, "Delete removes the selected state");
            var zoom = editor.ViewportZoom;
            var origin = editor.ViewportLocation;
            await NativePointer.WheelAsync(window, position, () => editor.ViewportLocation != origin);
            Require(editor.ViewportZoom == zoom, "The plain wheel must pan the state machine.");
            await NativePointer.WheelAsync(window, position, () => editor.ViewportZoom > zoom, control: true);
            Console.WriteLine("PASS StateMachine: native Shift+A, toggled connection, cut, selection, Delete, wheel pan and Ctrl+wheel zoom");
        }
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
                var expected = state == selectedState ? activeColor : state.IsEditable
                    ? Windows.UI.Color.FromArgb(255, 203, 204, 223) : Windows.UI.Color.FromArgb(255, 230, 175, 134);
                var border = node == null ? null : FindVisualOrNull<Border>(node, element => element.Name == "PART_Connector");
                Require(border?.Background is SolidColorBrush brush && brush.Color == expected,
                    $"The rendered node border disagrees with the active path at {state.Name}: expected {expected}, displayed {(border?.Background as SolidColorBrush)?.Color}.");
            }
            foreach (var edge in graph.Transitions)
            {
                var line = FindEdge(edge);
                if (line == null && edge != selectedEdge && !edge.IsActive)
                    continue;
                var expected = edge == selectedEdge ? activeColor : idleBrush.Color;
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

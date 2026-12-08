using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Nodify;
using Nodify.Calculator;
using Nodify.Calculator.WinUI;
using Nodify.UndoRedo;
using Windows.Foundation;
using ItemContainer = Nodify.ItemContainer;

namespace ContractClient;

public sealed partial class ContractView
{
    internal static async Task VerifyCalculatorAsync(Window window, CalculatorWorkspace workspace, bool nativeInput)
    {
        var calculator = workspace.Model.SelectedEditor!.Calculator;
        var source = (ExpressionOperationViewModel)calculator.Operations[1];
        var sum = (ExpandoOperationViewModel)calculator.Operations[2];
        var edge = calculator.Connections[1];
        Require(sum.Output!.Value == 5 && !calculator.History.CanUndo, "Expected the starter graph 2 + 3 = 5.");

        await WaitForAsync(() => edge.Output.Anchor.X > 0 && edge.Input.Anchor.X > edge.Output.Anchor.X,
            "The WinUI calculator must arrange its ports and update both model anchors");
        var graph = FindVisual<CalculatorGraph>(workspace, view => ReferenceEquals(view.Calculator, calculator));
        await VerifyInitialGridRenderingAsync(graph);
        VerifyGridUpdatePerformance();
        var editor = graph.GraphEditor;
        var sumContainer = (ItemContainer)editor.ContainerFromItem(sum);
        var sourceContainer = (ItemContainer)editor.ContainerFromItem(source);
        var sumPort = FindVisual<NodeOutput>(sumContainer, port => ReferenceEquals(port.DataContext, sum.Output));
        TextBlock Result() => FindVisual<TextBlock>(sumPort, label => AutomationProperties.GetName(label) == "Output value");
        await WaitForAsync(() => Result().Text == "5", "The bound result must display 5");
        var expression = FindVisual<TextBox>(sourceContainer, input => AutomationProperties.GetName(input) == "Expression");
        var undo = FindVisual<Button>(graph, button => Equals(button.Content, "Undo"));
        var redo = FindVisual<Button>(graph, button => Equals(button.Content, "Redo"));

        var visual = FindVisual<CircuitConnection>(editor, connection => ReferenceEquals(connection.DataContext, edge));
        if (nativeInput)
        {
            editor.SelectedConnection = edge;
            var remove = FindVisual<Button>(graph, button => Equals(button.Content, "Remove connection"));
            await WaitForAsync(() => remove.IsEnabled, "Selecting a connection must enable its removal command");
            await InvokeButtonAsync(remove, () => calculator.Connections.Count == 1);
        }
        else
        {
            visual.Remove();
        }

        Require(!calculator.Connections.Contains(edge) && !edge.Input.IsConnected && !edge.Output.IsConnected &&
            edge.Input.Value == 3 && sum.Output.Value == 5 && undo.IsEnabled,
            "Disconnect must preserve the input's last value and enable Undo.");
        var editedInput = FindVisual<NodeInput>(sumContainer, port => ReferenceEquals(port.DataContext, edge.Input));
        var editableValue = FindVisual<TextBox>(editedInput, input => AutomationProperties.GetName(input) == "Input value");
        Require(!editableValue.IsReadOnly, "The disconnected input must be editable.");
        expression.Text = "7";
        await WaitForAsync(() => source.Output!.Value == 7, "The expression editor must propagate edits through TwoWay binding");
        Require(Result().Text == "5" && edge.Input.Value == 3, "The disconnected input continued observing its old source.");

        await InvokeButtonAsync(undo, () => calculator.Connections.Count == 2 && Result().Text == "9");
        Require(ReferenceEquals(calculator.Connections[1], edge) && edge.Input.IsConnected && edge.Output.IsConnected &&
            editableValue.IsReadOnly && edge.Input.Value == 7 && redo.IsEnabled && !undo.IsEnabled,
            "Undo must restore the same edge, connector state, the current result and command availability.");
        await InvokeButtonAsync(redo, () => calculator.Connections.Count == 1 && Result().Text == "9");
        await InvokeButtonAsync(undo, () => calculator.Connections.Count == 2 && Result().Text == "9");
        expression.Text = "8";
        await WaitForAsync(() => Result().Text == "10", "The restored edge must continue propagating changes");
        Console.WriteLine("PASS Calculator: bound sum, connection removal, Undo/Redo, restored propagation");

        var addInput = FindVisual<Button>(sumContainer, button => Equals(button.Content, "Add input"));
        await InvokeButtonAsync(addInput, () => sum.Input.Count == 3);
        var newInput = sum.Input[2];
        var sourcePort = FindVisual<NodeOutput>(sourceContainer, port => ReferenceEquals(port.DataContext, edge.Output));
        NodeInput? targetPort = null;
        await WaitForAsync(() =>
        {
            targetPort = FindVisualOrNull<NodeInput>(sumContainer, port => ReferenceEquals(port.DataContext, newInput));
            return targetPort?.Editor == editor && targetPort.ActualWidth > 0;
        }, "The new input must be arranged");
        targetPort!.UpdateAnchor();
        sourcePort.BeginConnecting();
        sourcePort.UpdatePendingConnection(newInput.Anchor);
        sourcePort.EndConnecting();
        Require(newInput.IsConnected && sum.Output.Value == 18, "The pending connection must reach the dynamic sum input.");
        await InvokeButtonAsync(undo, () => sum.Output.Value == 18 && !newInput.IsConnected);
        expression.Text = "9";
        await WaitForAsync(() => Result().Text == "19", "Only the restored original connection must still follow the source");
        expression.Text = "{a} + {b}";
        await WaitForAsync(() => source.Input.Select(input => input.Title).SequenceEqual(new[] { "a", "b" }),
            "The expression must generate a port for each named argument");
        source.Input[0].Value = 2;
        source.Input[1].Value = 3;
        await WaitForAsync(() => Result().Text == "15", "The graph must combine the expression result and unchanged inputs");

        if (nativeInput)
        {
            await VerifyCalculatorPaletteAsync(window, graph, calculator);
            Console.WriteLine("PASS Calculator: operation menu, canvas position and palette drag/drop");
        }

        var menu = calculator.OperationsMenu;
        var nestedInfo = menu.AvailableOperations.Single(operation => operation.Type == OperationType.Calculator);
        menu.Location = new Point(32, 32);
        menu.CreateOperationCommand.Execute(nestedInfo);
        var nested = calculator.Operations.OfType<CalculatorOperationViewModel>().Single();
        await WaitForAsync(() => editor.ContainerFromItem(nested) is ItemContainer { IsLoaded: true }, "Nested calculator node");
        var nestedContainer = (ItemContainer)editor.ContainerFromItem(nested);
        Button? open = null;
        await WaitForAsync(() =>
        {
            open = FindVisualOrNull<Button>(nestedContainer, button => Equals(button.Content, "Open calculator"));
            return open is { IsLoaded: true };
        }, "The nested operation template must display an Open calculator button");
        await InvokeButtonAsync(open!, () => ReferenceEquals(workspace.Model.SelectedEditor?.Calculator, nested.InnerCalculator));
        var child = workspace.Model.SelectedEditor!;
        Require(child.Parent?.Calculator == calculator, "The nested tab must retain its parent.");
        workspace.Model.CloseEditor(child.Id);
        Require(ReferenceEquals(workspace.Model.SelectedEditor?.Calculator, calculator), "Closing the nested tab must restore the parent.");
        Console.WriteLine("PASS Calculator: dynamic port, pending connection, operation creation and nested tab");

        VerifyCalculatorHistory();
        Console.WriteLine("PASS Calculator Shared: nested batch and redo branch");

        async Task InvokeButtonAsync(Button button, Func<bool> completed)
        {
            Require(button.IsEnabled, $"The {button.Content} button must be enabled.");
            if (nativeInput && button.Content is "Undo" or "Redo" or "Remove connection")
            {
                var point = new Point(button.ActualWidth / 2, button.ActualHeight / 2);
                await NativePointer.ClickCalculatorAsync(window, NativePointer.ToScreen(window, button, point), completed);
            }
            else
            {
                var automation = new ButtonAutomationPeer(button);
                ((IInvokeProvider)automation.GetPattern(PatternInterface.Invoke)).Invoke();
                await WaitForAsync(completed, $"Invoke {button.Content}");
            }
        }
    }

    private static async Task VerifyCalculatorPaletteAsync(Window window, CalculatorGraph graphView, CalculatorViewModel calculator)
    {
        var editor = graphView.GraphEditor;
        int initialCount = calculator.Operations.Count;
        var palette = FindVisual<ListView>(graphView, list => AutomationProperties.GetName(list) == "Operations");

        var addButton = FindVisual<Button>(graphView, button => Equals(button.Content, "Add operation"));
        var menuPosition = editor.GetLocationInsideEditor(new Point(editor.ActualWidth / 2, editor.ActualHeight / 2), editor);
        var menu = (MenuFlyout)addButton.Flyout;
        bool opened = false;
        bool closed = false;
        menu.Opened += (_, _) => opened = true;
        menu.Closed += (_, _) => closed = true;
        Require(addButton.Focus(FocusState.Programmatic), "The operation menu button must accept focus.");
        await NativePointer.ClickCalculatorAsync(window,
            NativePointer.ToScreen(window, addButton, new Point(addButton.ActualWidth / 2, addButton.ActualHeight / 2)),
            () => opened);
        var addItem = menu.Items.OfType<MenuFlyoutItem>().Single(item => item.Text == "Add");
        Require(addItem.Command?.CanExecute(addItem.CommandParameter) == true, "The Add menu command must be bound.");
        addItem.Command!.Execute(addItem.CommandParameter);
        await WaitForAsync(() => calculator.Operations.Count == initialCount + 1, "The Add menu item must create an operation");
        menu.Hide();
        await WaitForAsync(() => closed, "The operation menu must close before the drag");
        Require(calculator.Operations[^1] is ExpandoOperationViewModel, "The canvas menu created the wrong operation.");
        CheckPoint(calculator.Operations[^1].Location, menuPosition.X, menuPosition.Y, "Canvas menu position", 2);

        var custom = calculator.OperationsMenu.AvailableOperations.Single(info => info.Type == OperationType.Expression);
        var item = (ListViewItem)palette.ContainerFromItem(custom);
        var dragSource = FindVisual<Border>(item, element => element.Name == "OperationPaletteItem");
        var start = NativePointer.ToScreen(window, dragSource, new Point(dragSource.ActualWidth / 2, dragSource.ActualHeight / 2));
        var drop = new Point(255, 24);
        await NativePointer.DragPaletteItemAsync(window, start, NativePointer.ToScreen(window, editor, drop),
            () => dragSource.Opacity < 1);
        await WaitForAsync(() => calculator.Operations.Count == initialCount + 2, "Dropping must create an expression node");
        Require(calculator.Operations[^1] is ExpressionOperationViewModel, "The palette drop created the wrong operation.");
        CheckPoint(calculator.Operations[^1].Location, drop.X, drop.Y, "Canvas drop position", 2);
    }

    private static void VerifyCalculatorHistory()
    {
        var history = new ActionsHistory();
        var trace = new List<string>();
        using (history.Batch("outer"))
        {
            history.ExecuteAction(new DelegateAction(() => trace.Add("do A"), () => trace.Add("undo A"), "A"));
            using (history.Batch("inner"))
                history.ExecuteAction(new DelegateAction(() => trace.Add("do B"), () => trace.Add("undo B"), "B"));
        }
        history.Undo();
        history.Redo();
        Require(trace.SequenceEqual(new[] { "do A", "do B", "undo B", "undo A", "do A", "do B" }),
            "The Shared batch must undo in reverse order and redo in forward order.");
        history.Undo();
        history.ExecuteAction(new DelegateAction(() => trace.Add("do C"), () => trace.Add("undo C"), "C"));
        Require(history.CanUndo && !history.CanRedo, "A new edit must discard the previous redo branch.");
    }
}

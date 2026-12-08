using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Nodify;
using Nodify.Calculator;
using Nodify.Calculator.WinUI;
using Nodify.UndoRedo;
using ScenarioConsumer;
using Windows.Foundation;
using Windows.Win32.UI.Input.KeyboardAndMouse;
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
        Require(editor.ActualGestures.Editor.Cutting.Value == null, "Calculator disables the cutting gesture in the WPF sample.");
        var sumContainer = (ItemContainer)editor.ContainerFromItem(sum);
        var sourceContainer = (ItemContainer)editor.ContainerFromItem(source);
        var sumPort = FindVisual<NodeOutput>(sumContainer, port => ReferenceEquals(port.DataContext, sum.Output));
        TextBlock Result() => FindVisual<TextBlock>(sumPort, label => AutomationProperties.GetName(label) == "Output value");
        await WaitForAsync(() => Result().Text == "5", "The bound result must display 5");
        var expression = FindVisual<TextBox>(sourceContainer, input => AutomationProperties.GetName(input) == "Expression");
        var canvasOrigin = editor.TransformToVisual(graph).TransformPoint(default);
        Require(Math.Abs(canvasOrigin.Y) < 1 && Math.Abs(editor.ActualHeight - graph.ActualHeight) < 1,
            "The graph must fill the Calculator tab from its top edge.");

        var visual = FindVisual<CircuitConnection>(editor, connection => ReferenceEquals(connection.DataContext, edge));
        if (nativeInput)
        {
            var port = NativePointer.ToScreen(window, (FrameworkElement)editor.ItemsPanelRoot, edge.Output.Anchor);
            await NativePointer.ClickConnectionAsync(window, port, () => calculator.Connections.Count == 1,
                modifier: VIRTUAL_KEY.VK_MENU);
        }
        else
        {
            visual.Remove();
        }

        Require(!calculator.Connections.Contains(edge) && !edge.Input.IsConnected && !edge.Output.IsConnected &&
            edge.Input.Value == 3 && sum.Output.Value == 5 && calculator.UndoCommand.CanExecute(null),
            "Disconnect must preserve the input's last value and enable Undo.");
        var editedInput = FindVisual<NodeInput>(sumContainer, port => ReferenceEquals(port.DataContext, edge.Input));
        var editableValue = FindVisual<TextBox>(editedInput, input => AutomationProperties.GetName(input) == "Input value");
        Require(!editableValue.IsReadOnly, "The disconnected input must be editable.");
        expression.Text = "7";
        await WaitForAsync(() => source.Output!.Value == 7, "The expression editor must propagate edits through TwoWay binding");
        Require(Result().Text == "5" && edge.Input.Value == 3, "The disconnected input continued observing its old source.");

        await HistoryShortcutAsync(false, () => calculator.Connections.Count == 2 && Result().Text == "9");
        Require(ReferenceEquals(calculator.Connections[1], edge) && edge.Input.IsConnected && edge.Output.IsConnected &&
            editableValue.IsReadOnly && edge.Input.Value == 7 && calculator.RedoCommand.CanExecute(null) && !calculator.UndoCommand.CanExecute(null),
            "Undo must restore the same edge, connector state, the current result and command availability.");
        await HistoryShortcutAsync(true, () => calculator.Connections.Count == 1 && Result().Text == "9");
        await HistoryShortcutAsync(false, () => calculator.Connections.Count == 2 && Result().Text == "9");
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
        if (nativeInput)
        {
            var canvas = (FrameworkElement)editor.ItemsPanelRoot;
            await NativePointer.DragAsync(window, NativePointer.ToScreen(window, canvas, edge.Output.Anchor),
                NativePointer.ToScreen(window, canvas, newInput.Anchor), false, () => sourcePort.IsPendingConnection,
                () => PendingConnection.GetIsOverElement(targetPort), settleCursor: true);
        }
        else
        {
            sourcePort.BeginConnecting();
            sourcePort.UpdatePendingConnection(newInput.Anchor);
            sourcePort.EndConnecting();
        }
        Require(newInput.IsConnected && sum.Output.Value == 18, "The pending connection must reach the dynamic sum input.");
        await HistoryShortcutAsync(false, () => sum.Output.Value == 18 && !newInput.IsConnected);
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

        if (nativeInput)
        {
            var point = NativePointer.ToScreen(window, editor, new Point(16, 16));
            Require(editor.Focus(FocusState.Programmatic), "Focus the graph for selection commands.");
            var sourceHeader = await HeaderAsync(source);
            var headerPoint = NativePointer.ToScreen(window, sourceHeader, new Point(12, sourceHeader.ActualHeight / 2));
            await NativePointer.ClickCalculatorAsync(window, headerPoint, () => calculator.SelectedOperations.Contains(source));
            var field = FindVisual<TextBox>((ItemContainer)editor.ContainerFromItem(source),
                input => AutomationProperties.GetName(input) == "Expression");
            string formula = field.Text;
            Require(field.Focus(FocusState.Programmatic), "Focus the expression field.");
            field.SelectAll();
            await NativePointer.PressKeyAsync(window, point, VIRTUAL_KEY.VK_C, null,
                () => field.Text.Equals("c", StringComparison.OrdinalIgnoreCase), "Type C into the expression");
            Require(!calculator.Operations.OfType<OperationGroupViewModel>().Any(), "Typing C must not group nodes.");
            field.Text = formula;
            Require(editor.Focus(FocusState.Programmatic), "Return keyboard focus to the graph.");
            await NativePointer.PressKeyAsync(window, point, VIRTUAL_KEY.VK_C, null,
                () => calculator.Operations.OfType<OperationGroupViewModel>().Any(), "Group selected operation with C");
            await NativePointer.PressKeyAsync(window, point, VIRTUAL_KEY.VK_DELETE, null,
                () => !calculator.Operations.Contains(source), "Delete the selection");
            await HistoryShortcutAsync(false, () => calculator.Operations.Contains(source));
            Console.WriteLine("PASS Calculator: text entry, C to group, Delete and Ctrl+Z to restore");
        }

        var menu = calculator.OperationsMenu;
        var nestedInfo = menu.AvailableOperations.Single(operation => operation.Type == OperationType.Calculator);
        menu.Location = new Point(32, 32);
        menu.CreateOperationCommand.Execute(nestedInfo);
        var nested = calculator.Operations.OfType<CalculatorOperationViewModel>().Single();
        await WaitForAsync(() => editor.ContainerFromItem(nested) is ItemContainer { IsLoaded: true }, "Nested calculator node");
        if (nativeInput)
        {
            var header = await HeaderAsync(nested);
            var point = NativePointer.ToScreen(window, header, new Point(header.ActualWidth / 2, header.ActualHeight / 2));
            await NativePointer.ClickConnectionAsync(window, point,
                () => ReferenceEquals(workspace.Model.SelectedEditor?.Calculator, nested.InnerCalculator), doubleClick: true);
        }
        else
        {
            workspace.Model.SelectedEditor!.OpenCalculatorCommand.Execute(nested.InnerCalculator);
        }
        var child = workspace.Model.SelectedEditor!;
        Require(child.Parent?.Calculator == calculator, "The nested tab must retain its parent.");
        workspace.Model.CloseEditor(child.Id);
        Require(ReferenceEquals(workspace.Model.SelectedEditor?.Calculator, calculator), "Closing the nested tab must restore the parent.");
        Console.WriteLine("PASS Calculator: dynamic port, pending connection, operation creation and nested tab");

        VerifyCalculatorHistory();
        Console.WriteLine("PASS Calculator Shared: nested batch and redo branch");
        if (nativeInput)
        {
            var point = NativePointer.ToScreen(window, workspace, new Point(32, 24));
            var parent = workspace.Model.SelectedEditor;
            int count = workspace.Model.Editors.Count;
            var theme = workspace.ActualTheme;
            await NativePointer.PressKeyAsync(window, point, VIRTUAL_KEY.VK_T, VIRTUAL_KEY.VK_CONTROL,
                () => workspace.ActualTheme != theme, "Switch calculator theme");
            await NativePointer.PressKeyAsync(window, point, VIRTUAL_KEY.VK_N, VIRTUAL_KEY.VK_CONTROL,
                () => workspace.Model.Editors.Count == count + 1, "Open calculator tab");
            await NativePointer.PressKeyAsync(window, point, VIRTUAL_KEY.VK_W, VIRTUAL_KEY.VK_CONTROL,
                () => workspace.Model.Editors.Count == count && workspace.Model.SelectedEditor == parent, "Close calculator tab");
            Console.WriteLine("PASS Calculator: native connector drag, Ctrl+T, Ctrl+N and Ctrl+W");
        }

        Task<FrameworkElement> HeaderAsync(OperationViewModel operation) =>
            CalculatorGifChecks.ReadyAsync(() => editor.ContainerFromItem(operation) is ItemContainer item
                ? FindVisualOrNull<FrameworkElement>(item, element => element.Name == "HeaderContainer" && element.ActualWidth > 0)
                : null, $"the {operation.Title} header");

        async Task HistoryShortcutAsync(bool redo, Func<bool> completed)
        {
            var command = redo ? calculator.RedoCommand : calculator.UndoCommand;
            Require(command.CanExecute(null), "The requested history command must be available.");
            if (nativeInput)
            {
                Require(editor.Focus(FocusState.Programmatic), "Return keyboard focus to the graph.");
                await NativePointer.PressKeyAsync(window, NativePointer.ToScreen(window, editor, new Point(24, 16)),
                    redo ? VIRTUAL_KEY.VK_Y : VIRTUAL_KEY.VK_Z, VIRTUAL_KEY.VK_CONTROL, completed, redo ? "Redo" : "Undo");
            }
            else
            {
                command.Execute(null);
                await WaitForAsync(completed, "Apply history command");
            }
        }

        static async Task InvokeButtonAsync(Button button, Func<bool> completed)
        {
            Require(button.IsEnabled, $"The {button.Content} button must be enabled.");
            var automation = new ButtonAutomationPeer(button);
            ((IInvokeProvider)automation.GetPattern(PatternInterface.Invoke)).Invoke();
            await WaitForAsync(completed, $"Invoke {button.Content}");
        }
    }

    private static async Task VerifyCalculatorPaletteAsync(Window window, CalculatorGraph graphView, CalculatorViewModel calculator)
    {
        var editor = graphView.GraphEditor;
        int initialCount = calculator.Operations.Count;
        var palette = FindVisual<ListView>(graphView, list => AutomationProperties.GetName(list) == "Operations");

        Require(editor.Focus(FocusState.Programmatic), "Focus the graph for the keyboard context menu.");
        var keyboardPoint = NativePointer.ToScreen(window, editor, new Point(16, 16));
        await NativePointer.PressKeyAsync(window, keyboardPoint, VIRTUAL_KEY.VK_F10, VIRTUAL_KEY.VK_SHIFT,
            () => calculator.OperationsMenu.IsVisible, "Open operations with Shift+F10");
        CheckPoint(calculator.OperationsMenu.Location, editor.ViewportLocation.X + editor.ViewportSize.Width / 3,
            editor.ViewportLocation.Y + editor.ViewportSize.Height / 3, "Keyboard context menu position", 1);
        await WaitForAsync(() => VisualTreeHelper.GetOpenPopupsForXamlRoot(editor.XamlRoot).Count != 0,
            "Show the keyboard context menu");
        await NativePointer.PressKeyAsync(window, keyboardPoint, VIRTUAL_KEY.VK_ESCAPE, null,
            () => !calculator.OperationsMenu.IsVisible, "Dismiss operations with Escape");

        var menuPoint = new Point(32, 16);
        var menuPosition = editor.GetLocationInsideEditor(menuPoint, editor);
        await NativePointer.ClickAsync(window, NativePointer.ToScreen(window, editor, menuPoint), true, false,
            () => calculator.OperationsMenu.IsVisible);
        MenuFlyoutItem? addItem = null;
        await WaitForAsync(() =>
        {
            addItem = VisualTreeHelper.GetOpenPopupsForXamlRoot(graphView.XamlRoot)
                .Select(popup => FindVisualOrNull<MenuFlyoutItem>(popup.Child, item => item.Text == "Add"))
                .FirstOrDefault(item => item is { ActualWidth: > 0 });
            return addItem != null;
        }, "Find Add in the graph context menu");
        var addPoint = NativePointer.ToScreen(window, addItem!, new Point(addItem!.ActualWidth / 2, addItem.ActualHeight / 2));
        await new CalculatorGifInput(window).ClickAsync(addPoint);
        await WaitForAsync(() => calculator.Operations.Count == initialCount + 1, "Create the operation from the context menu");
        await WaitForAsync(() => !calculator.OperationsMenu.IsVisible, "Dismiss the context menu");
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

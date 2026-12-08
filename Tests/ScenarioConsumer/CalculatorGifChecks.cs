using System.Globalization;
using Nodify;
using Nodify.Calculator;
using DrawingPoint = System.Drawing.Point;
using GraphItem = Nodify.ItemContainer;
#if SCENARIO_WPF
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
#else
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Input;
using Windows.Foundation;
using GridPath = Microsoft.UI.Xaml.Shapes.Path;
#endif

namespace ScenarioConsumer;

internal static class CalculatorGifChecks
{
    internal static async Task VerifyAsync(Window window, FrameworkElement view, CalculatorViewModel graph,
        Func<CalculatorOperationViewModel, Task<FrameworkElement>> openChild)
    {
        var input = new CalculatorGifInput(window);
        graph.Connections.Clear();
        graph.Operations.Clear();
        graph.Zoom = 0.65;
        var add = AddOperation("Add", 45, 50);
        var subtract = AddOperation("Subtract", 480, 80);
        var abs = AddOperation("Abs", 760, 112);
        var pi = AddOperation("PI", 50, 315);
        var editor = await FindEditorAsync(view, graph);
        await VerifyGridAsync(view, editor);
        Record("grid", editor.GridCellSize);

        await TypeAsync(await FindInputFieldAsync(editor, add, 0), "50", () => add.Input[0].Value == 50);
        await TypeAsync(await FindInputFieldAsync(editor, add, 1), "35", () => add.Output!.Value == 85);
        await TypeAsync(await FindInputFieldAsync(editor, subtract, 0), "25", () => subtract.Input[0].Value == 25);
        await LinkAsync(editor, graph, add, subtract, 1);
        await LinkAsync(editor, graph, subtract, abs, 0);
        Require(add.Output!.Value == 85 && subtract.Output!.Value == -60 && abs.Output!.Value == 60, "the initial GIF graph");
        Record("initial", "85,-60,60");

        editor.UpdateLayout();
        var piContainer = await ReadyAsync(() => Container(editor, pi) is { ActualWidth: > 0 } item && item.Location == pi.Location
            ? item : null, "the positioned PI container");
        var dragSurface = Find<FrameworkElement>(piContainer, element =>
            element.Name == "HeaderContainer" && element.ActualWidth > 0) ?? piContainer;
        var piStart = input.Screen(dragSurface, Math.Min(25, dragSurface.ActualWidth / 2), dragSurface.ActualHeight / 2);
        var graphStart = GraphPoint(editor, pi.Location.X, pi.Location.Y);
        var graphFinish = GraphPoint(editor, pi.Location.X + 85, pi.Location.Y + 45);
        var piEnd = new DrawingPoint(piStart.X + graphFinish.X - graphStart.X, piStart.Y + graphFinish.Y - graphStart.Y);
        var oldPiLocation = pi.Location;
#if SCENARIO_WPF
        await input.DragAsync(piStart, piEnd, () => CalculatorGifInput.WaitForAsync(() => editor.IsDragging, "start a node drag"));
#else
        string? piPress = null;
        PointerEventHandler tracePi = (_, args) =>
            piPress = $"{args.GetCurrentPoint(piContainer).Position} on {args.OriginalSource?.GetType().Name}" +
                $" '{(args.OriginalSource as FrameworkElement)?.Name}', modifiers {args.KeyModifiers}";
        editor.AddHandler(UIElement.PointerPressedEvent, tracePi, handledEventsToo: true);
        try
        {
            await ContractClient.NativePointer.DragAsync(window, piStart, piEnd, middleButton: false,
                captured: () => piContainer.PointerCaptures is { Count: > 0 },
                moved: () => editor.IsDragging, settleCursor: true);
        }
        catch (TimeoutException error)
        {
            throw new InvalidOperationException($"PI drag {piStart} -> {piEnd}, press {piPress ?? "<none>"}, bounds {piContainer.Bounds}.", error);
        }
        finally
        {
            editor.RemoveHandler(UIElement.PointerPressedEvent, tracePi);
        }
#endif
        await CalculatorGifInput.WaitForAsync(() => pi.Location != oldPiLocation, "commit the PI drag");
        Require(pi.Location.X % 15 == 0 && pi.Location.Y % 15 == 0, "native node drag must snap both coordinates to 15 DIP");
        Record("snap", true);

        await input.ClickAsync(GraphPoint(editor, 320, 290), right: true);
        await CalculatorGifInput.WaitForAsync(() => graph.OperationsMenu.IsVisible, "open operations via right click");
        await ChooseAsync(editor, "Custom");
        await CalculatorGifInput.WaitForAsync(() => graph.Operations.OfType<ExpressionOperationViewModel>().Any(),
            "add Custom using the context menu");
        var custom = graph.Operations.OfType<ExpressionOperationViewModel>().Single();
        var customContainer = await ReadyAsync(() => Container(editor, custom), "the Custom node");
        const string formula = "{a} + {b} - 3";
        var expression = await ReadyAsync(() => Find<TextBox>(customContainer, field => field.Text == custom.Expression && field.ActualWidth > 0),
            "the expression editor");
        await TypeAsync(expression, formula, () => custom.Expression == formula && custom.Input.Count == 2);
        Require(custom.Input.Select(port => port.Title).SequenceEqual(new[] { "a", "b" }), "identical named expression ports");
        Record("custom-ports", "a,b");
        await LinkAsync(editor, graph, abs, custom, 0);
        try
        {
            await CalculatorGifInput.WaitForAsync(() => Math.Abs(custom.Output!.Value - 57) < 1E-12, "Custom must show 57 after Abs");
        }
        catch (TimeoutException error)
        {
            throw new InvalidOperationException($"Custom '{custom.Expression}' inputs {string.Join(", ", custom.Input.Select(port => port.Value))}; result {custom.Output!.Value:R}.", error);
        }
        await CheckDisplayedValueAsync(57);
        Record("partial", custom.Output!.Value.ToString("F12", CultureInfo.InvariantCulture));
        await LinkAsync(editor, graph, pi, custom, 1);
        await CalculatorGifInput.WaitForAsync(() => Math.Abs(custom.Output!.Value - (57 + Math.PI)) < 1E-12, "the final Custom value");
        Require(graph.Connections.Count == 4 &&
            custom.Input.All(port => port.IsConnected), "the complete GIF graph");
        await CheckDisplayedValueAsync(57 + Math.PI);
        Record("final", custom.Output!.Value.ToString("F12", CultureInfo.InvariantCulture));
        Record("links", graph.Connections.Count);

        var pending = await ReadyAsync(() => Find<PendingConnection>(editor, element => ReferenceEquals(element.DataContext, graph.PendingConnection)),
            "the pending overlay");
        await DropOnCanvasAsync(390, 195);
        var drawnLine = Find<LineConnection>(pending, line => line.Stroke != null &&
            line.StrokeDashArray is { Count: > 0 } && line.Source != line.Target);
        Require(pending.Visibility == Visibility.Visible && drawnLine != null && graph.Connections.Count == 4,
            "the dashed line must remain visible while the menu is open without committing an edge");
        Record("pending-menu", true);
        await ChooseAsync(editor, "Abs", useKeyboard: true);
        try
        {
            await CalculatorGifInput.WaitForAsync(() => graph.Connections.Count == 5 && !graph.OperationsMenu.IsVisible &&
                pending.Visibility == Visibility.Collapsed, "create the selected operation, connect it and hide the line");
        }
        catch (TimeoutException error)
        {
            throw new InvalidOperationException($"Operations {graph.Operations.Count}, edges {graph.Connections.Count}, menu {graph.OperationsMenu.IsVisible}, " +
                $"pending {graph.PendingConnection.IsVisible}/{pending.Visibility}, last node {graph.Operations.Last().Title}.", error);
        }
        var newEdge = graph.Connections.Last();
        Require(ReferenceEquals(newEdge.Output, pi.Output) && newEdge.Input.Operation?.Title == "Abs" &&
            Math.Abs(newEdge.Input.Operation!.Location.X - 390) < 3 &&
            Math.Abs(newEdge.Input.Operation.Location.Y - 195) < 3, "auto-connect from PI at the drop point");
        Record("pending-commit", true);

        await DropOnCanvasAsync(210, 192);
        await input.ClickAsync(GraphPoint(editor, 49, 228));
        await CalculatorGifInput.WaitForAsync(() => !graph.OperationsMenu.IsVisible && pending.Visibility == Visibility.Collapsed &&
            !graph.PendingConnection.IsVisible, "hide the line after dismissing the menu");
        Require(graph.Connections.Count == 5, "dismissal must preserve the graph");
        Record("pending-cancel", true);

#if !SCENARIO_WPF
        await CalculatorGifInput.WaitForAsync(() => VisualTreeHelper.GetOpenPopupsForXamlRoot(editor.XamlRoot).Count == 0,
            "finish dismissing the operation flyout");
#endif
        var nested = (CalculatorOperationViewModel)AddOperation("Calculator", 40, 100);
#if !SCENARIO_WPF
        await OpenNestedTabAsync();
#endif
        var childView = await openChild(nested);
        var child = nested.InnerCalculator;
        var childEditor = await FindEditorAsync(childView, child);
        var parameters = (CalculatorInputOperationViewModel)child.Operations[0];
        var result = child.Operations[1];
        child.Zoom = 0.8;
        parameters.Location = new Point(50, 90);
        result.Location = new Point(455, 100);
        await VerifyGridAsync(childView, childEditor);
        var parameterContainer = await ReadyAsync(() => Container(childEditor, parameters) is { } item &&
            item.Location == parameters.Location && item.ActualWidth > 0 ? item : null, "the positioned Input Parameters node");
        childEditor.UpdateLayout();
        var addParameter = await ReadyAsync(() => Find<Button>(parameterContainer, button =>
            button.Command == parameters.AddOutputCommand && button.IsEnabled && button.ActualWidth > 0),
            "the add-parameter button");
        await input.ClickAsync(input.Center(addParameter));
        await CalculatorGifInput.WaitForAsync(() => parameters.Output.Count == 2 && nested.Input.Count == 2, "add In 1");
        var output = await FindPortAsync<NodeOutput>(childEditor, parameters, parameters.Output[1]);
        var destination = await FindPortAsync<NodeInput>(childEditor, result, result.Input[0]);
        await DragPortAsync(output, destination, () => child.Connections.Count == 1);
        nested.Input[1].Value = 42;
        await CalculatorGifInput.WaitForAsync(() => nested.Output!.Value == 42, "transfer the child parameter's value");
        Require(parameters.Output[1].Anchor != default && parameters.Output[1].IsConnected && output.IsConnected &&
            Find<TextBlock>(output, text => text.Text == "In 1") != null, "the parameter template must bind name, anchor and connection state");
        Record("parameter", nested.Output!.Value);

        return;

#if !SCENARIO_WPF
        async Task OpenNestedTabAsync()
        {
            var header = await ReadyAsync(() => Find<FrameworkElement>(Container(editor, nested),
                element => element.Name == "HeaderContainer" && element.ActualWidth > 0),
                "the nested Calculator header");
            await ContractClient.NativePointer.ClickConnectionAsync(window, input.Center(header),
                () => !editor.IsLoaded, doubleClick: true);
        }
#endif

        OperationViewModel AddOperation(string name, double x, double y)
        {
            var info = graph.OperationsMenu.AvailableOperations.Single(operation => operation.Title == name);
            var operation = OperationFactory.GetOperation(info);
            operation.Location = new Point(x, y);
            graph.Operations.Add(operation);
            return operation;
        }

        DrawingPoint GraphPoint(NodifyEditor graphEditor, double x, double y) => input.Screen(graphEditor,
            (x - graphEditor.ViewportLocation.X) * graphEditor.ViewportZoom,
            (y - graphEditor.ViewportLocation.Y) * graphEditor.ViewportZoom);

        async Task TypeAsync(TextBox field, string text, Func<bool> committed)
        {
            await input.ActivateAsync();
#if SCENARIO_WPF
            field.Focus();
            await CalculatorGifInput.WaitForAsync(() => field.IsKeyboardFocusWithin, "focus the text field");
#else
            field.Focus(FocusState.Programmatic);
            await CalculatorGifInput.WaitForAsync(() => field.FocusState != FocusState.Unfocused, "focus the text field");
#endif
            CalculatorGifInput.ReplaceText(text);
            await CalculatorGifInput.WaitForAsync(committed, $"commit {text}");
        }

        async Task CheckDisplayedValueAsync(double expected)
        {
            var port = await FindPortAsync<NodeOutput>(editor, custom, custom.Output!);
            await CalculatorGifInput.WaitForAsync(() =>
#if SCENARIO_WPF
                Find<TextBox>(port, field => MatchesNumber(field.Text, expected)) != null,
#else
                Find<TextBlock>(port, label => MatchesNumber(label.Text, expected)) != null,
#endif
                "display the Custom result on its output");
        }

        static bool MatchesNumber(string text, double expected) =>
            double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out double value) &&
            Math.Abs(value - expected) < 1E-10;

        async Task ChooseAsync(NodifyEditor graphEditor, string operation, bool useKeyboard = false)
        {
#if SCENARIO_WPF
            var command = await ReadyAsync(() => Find<Button>(graphEditor, button =>
                Equals(button.Content, operation) && button.IsVisible && button.ActualWidth > 0), $"the {operation} menu item");
#else
            var command = await ReadyAsync(() => VisualTreeHelper.GetOpenPopupsForXamlRoot(graphEditor.XamlRoot)
                .Select(popup => Find<MenuFlyoutItem>(popup.Child, item => item.Text == operation && item.ActualWidth > 0))
                .FirstOrDefault(item => item != null), $"the {operation} menu item");
            if (useKeyboard)
            {
                Require(command.Focus(FocusState.Programmatic), $"focus the {operation} menu item");
                await CalculatorGifInput.WaitForAsync(() => ReferenceEquals(FocusManager.GetFocusedElement(graphEditor.XamlRoot), command),
                    $"confirm keyboard focus on the {operation} menu item");
                CalculatorGifInput.PressEnter();
                return;
            }
#endif
            await input.ClickAsync(input.Center(command));
        }

        async Task LinkAsync(NodifyEditor graphEditor, CalculatorViewModel calculator,
            OperationViewModel from, OperationViewModel to, int index)
        {
            var outputModel = from.Output!;
            var inputModel = to.Input[index];
            var source = await FindPortAsync<NodeOutput>(graphEditor, from, outputModel);
            var target = await FindPortAsync<NodeInput>(graphEditor, to, inputModel);
            await DragPortAsync(source, target, () => calculator.Connections.Any(edge =>
                ReferenceEquals(edge.Input, inputModel) && ReferenceEquals(edge.Output, outputModel)));
        }

        async Task DragPortAsync(Connector source, Connector target, Func<bool> connected)
        {
            var from = await PortPointAsync(source);
            var to = await PortPointAsync(target);
#if !SCENARIO_WPF
            var owner = source.Editor!;
            string? press = null;
            var expected = source.TransformToVisual(owner).TransformPoint(new Point());
            PointerEventHandler trace = (_, args) =>
                press = $"{args.GetCurrentPoint(owner).Position} on {args.OriginalSource?.GetType().Name}" +
                    $" '{(args.OriginalSource as FrameworkElement)?.Name}', source local {args.GetCurrentPoint(source).Position}, " +
                    $"viewport {owner.ViewportLocation} at {owner.ViewportZoom}.";
            owner.AddHandler(UIElement.PointerPressedEvent, trace, handledEventsToo: true);
            try
            {
#endif
#if SCENARIO_WPF
                await input.DragAsync(from, to, () => CalculatorGifInput.WaitForAsync(
                    () => source.IsPendingConnection, "start a native connection"));
#else
                await ContractClient.NativePointer.DragAsync(window, from, to, middleButton: false,
                    captured: () => source.PointerCaptures is { Count: > 0 },
                    moved: () => source.IsPendingConnection, settleCursor: true);
#endif
                await CalculatorGifInput.WaitForAsync(connected, "commit the native connection");
#if !SCENARIO_WPF
            }
            catch (TimeoutException error)
            {
                throw new InvalidOperationException($"Drag {from} -> {to}; source {source.Anchor} (element at {expected}); press {press ?? "<none>"}.", error);
            }
            finally
            {
                owner.RemoveHandler(UIElement.PointerPressedEvent, trace);
            }
#endif
        }

        async Task DropOnCanvasAsync(double x, double y)
        {
            var source = await FindPortAsync<NodeOutput>(editor, pi, pi.Output!);
            var from = await PortPointAsync(source);
            var to = GraphPoint(editor, x, y);
#if SCENARIO_WPF
            await input.DragAsync(from, to, () =>
                CalculatorGifInput.WaitForAsync(() => source.IsPendingConnection && pending.Visibility == Visibility.Visible,
                    "show the temporary line during the drag"));
#else
            await ContractClient.NativePointer.DragAsync(window, from, to, middleButton: false,
                captured: () => source.PointerCaptures is { Count: > 0 },
                moved: () => pending.Visibility == Visibility.Visible && Math.Abs(pending.TargetAnchor.X - x) < 3,
                settleCursor: true);
#endif
            await CalculatorGifInput.WaitForAsync(() => graph.OperationsMenu.IsVisible && graph.PendingConnection.IsVisible &&
                !source.IsPendingConnection, "release the pointer and open the operation menu from a drop on the canvas");
        }

        async Task<DrawingPoint> PortPointAsync(Connector port)
        {
            var element = await ReadyAsync(() => Find<FrameworkElement>(port, candidate =>
                candidate.Name == "PART_Connector" && candidate.ActualWidth > 0), "the connector's hit-test area");
            return input.Center(element);
        }
    }

    private static async Task VerifyGridAsync(FrameworkElement view, NodifyEditor editor)
    {
        Require(editor.GridCellSize == 15, "the editor must use a 15-DIP grid");
#if SCENARIO_WPF
        Require(editor.Background is DrawingBrush { Viewport.Width: 15 }, "the WPF fine grid is absent");
        Require(Find<Grid>(view, grid => grid.Background is DrawingBrush { Viewport.Width: 150 }) != null,
            "the WPF coarse grid is absent");
#else
        var fine = await ReadyAsync(() => Find<GridPath>(view, path => path.Name == "FineGrid"), "the fine grid");
        var coarse = await ReadyAsync(() => Find<GridPath>(view, path => path.Name == "CoarseGrid"), "the coarse grid");
        await CalculatorGifInput.WaitForAsync(() => Spacing(fine, 15 * editor.ViewportZoom) && Spacing(coarse, 150 * editor.ViewportZoom),
            "grid geometry must follow the zoom");
        static bool Spacing(GridPath path, double expected) =>
            path.Data is GeometryGroup { Children.Count: > 1 } geometry && geometry.Children[1] is LineGeometry line &&
            path.RenderTransform is CompositeTransform transform && Math.Abs(line.StartPoint.X * transform.ScaleX - expected) < 0.001;
#endif
        await Task.CompletedTask;
    }

    private static Task<NodifyEditor> FindEditorAsync(FrameworkElement view, CalculatorViewModel calculator) =>
        ReadyAsync(() => Find<NodifyEditor>(view, editor => editor.ActualWidth > 0 &&
#if SCENARIO_WPF
            ReferenceEquals(editor.DataContext, calculator)
#else
            ReferenceEquals(editor.ItemsSource, calculator.Operations)
#endif
        ), "the Calculator editor");

    private static Task<TextBox> FindInputFieldAsync(NodifyEditor editor, OperationViewModel operation, int index) =>
        ReadyAsync(() => Find<TextBox>(Find<NodeInput>(Container(editor, operation),
            port => ReferenceEquals(port.DataContext, operation.Input[index])), field => field.ActualWidth > 0),
            "an editable numeric input");

    private static Task<T> FindPortAsync<T>(NodifyEditor editor, OperationViewModel operation, ConnectorViewModel model)
        where T : Connector =>
        ReadyAsync(() => Find<T>(Container(editor, operation), port =>
            ReferenceEquals(port.DataContext, model) && port.Editor == editor && port.ActualWidth > 0), $"the {typeof(T).Name} port");

    private static GraphItem? Container(NodifyEditor editor, OperationViewModel operation) =>
#if SCENARIO_WPF
        editor.ItemContainerGenerator.ContainerFromItem(operation) as GraphItem;
#else
        editor.ContainerFromItem(operation) as GraphItem;
#endif

    internal static T? Find<T>(DependencyObject? root, Predicate<T> match) where T : DependencyObject
    {
        if (root == null)
            return null;
        if (root is T found && match(found))
            return found;
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            if (Find(VisualTreeHelper.GetChild(root, i), match) is { } child)
                return child;
        }
        return null;
    }

    internal static async Task<T> ReadyAsync<T>(Func<T?> find, string description) where T : class
    {
        T? result = null;
        await CalculatorGifInput.WaitForAsync(() => (result = find()) != null, description);
        return result!;
    }

    private static void Record(string name, object value) =>
        Console.WriteLine($"SCENARIO calculator-gif.{name}={Convert.ToString(value, CultureInfo.InvariantCulture)}");

    private static void Require(bool condition, string description)
    {
        if (!condition)
            throw new InvalidOperationException($"Calculator GIF: {description}");
    }
}

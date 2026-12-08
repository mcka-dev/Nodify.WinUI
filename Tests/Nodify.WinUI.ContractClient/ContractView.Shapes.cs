using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using ShapeVisual = Microsoft.UI.Xaml.Shapes.Shape;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Nodify;
using Nodify.Shapes.Canvas;
using Nodify.Shapes.WinUI;
using Windows.Foundation;
using Windows.Win32.UI.Input.KeyboardAndMouse;
using ItemContainer = Nodify.ItemContainer;
using static Nodify.ContractTests.ShapesScenario;

namespace ContractClient;

public sealed partial class ContractView
{
    private static void VerifyShapesToolbars(ShapesWorkspace workspace)
    {
        var viewport = FindVisual<Border>(workspace, border => border.Name == "ViewportToolbar");
        var drawing = FindVisual<Border>(workspace, border => border.Name == "DrawingToolbar");
        var participants = FindVisual<ItemsControl>(workspace, items => items.Name == "Participants");
        var viewportButtons = ((StackPanel)viewport.Child).Children.Cast<Button>();
        var drawingControls = ((StackPanel)drawing.Child).Children;
        var tools = (ListBox)drawingControls[0];
        Require(viewportButtons.Select(AutomationProperties.GetName).SequenceEqual(
            new[] { "Zoom in", "Zoom out", "Fit to screen", "Toggle canvas lock" }),
            "The viewport toolbar must match the WPF button order.");
        Require(tools.Items.Cast<ListBoxItem>().Select(AutomationProperties.GetName)
            .SequenceEqual(new[] { "Select", "Ellipse", "Rectangle", "Triangle" }) &&
            tools.SelectedIndex == (int)CanvasTool.None &&
            drawingControls.Skip(1).Select(AutomationProperties.GetName).SequenceEqual(new[] { "Undo", "Redo" }),
            "Select, ellipse, rectangle, triangle, undo and redo must share the centered toolbar.");
        var selectedTool = (ListBoxItem)tools.ContainerFromIndex(0);
        Require(FindVisual<Border>(selectedTool, border => border.Name == "SelectedOutline").Visibility == Visibility.Visible,
            "The selected drawing tool must have its outline.");
        for (int index = 0; index < tools.Items.Count; index++)
        {
            var item = (ListBoxItem)tools.ContainerFromIndex(index);
            Require(FindVisualOrNull<Microsoft.UI.Xaml.Shapes.Path>(item, path => path.Data != null) != null,
                $"The drawing tool {AutomationProperties.GetName(item)} must display its pictogram.");
        }
        workspace.Model.CanvasToolbar.SelectedTool = CanvasTool.Rectangle;
        Require(tools.SelectedIndex == (int)CanvasTool.Rectangle, "The selected icon must follow the drawing tool.");
        tools.SelectedIndex = 0;
        Require(workspace.Model.CanvasToolbar.SelectedTool == CanvasTool.None, "The tool selection must update the model.");

        Point viewportPosition = viewport.TransformToVisual(workspace).TransformPoint(default);
        Point drawingPosition = drawing.TransformToVisual(workspace).TransformPoint(default);
        Point participantsPosition = participants.TransformToVisual(workspace).TransformPoint(default);
        Require(Math.Abs(viewportPosition.X - 20) < 1 &&
            Math.Abs(drawingPosition.X + drawing.ActualWidth / 2 - workspace.ActualWidth / 2) < 1 &&
            Math.Abs(participantsPosition.X + participants.ActualWidth - (workspace.ActualWidth - 20)) < 1 &&
            Math.Abs(viewportPosition.Y + viewport.ActualHeight - (workspace.ActualHeight - 20)) < 1 &&
            Math.Abs(drawingPosition.Y + drawing.ActualHeight - (workspace.ActualHeight - 20)) < 1 &&
            Math.Abs(participantsPosition.Y + participants.ActualHeight - (workspace.ActualHeight - 20)) < 1,
            "The three overlays must sit at the bottom of the canvas with the WPF margins.");

        var avatar = FindVisual<Button>(participants, _ => true);
        Require(avatar.ActualWidth == 28 && avatar.ActualHeight == 28 && avatar.Content is string { Length: 1 } &&
            avatar.Command == workspace.GraphEditor.Commands.BringIntoView && avatar.CommandParameter is Point,
            "A participant badge must show an initial and navigate to the cursor.");
        Console.WriteLine("PASS Shapes: bottom toolbars, WPF command order and participant badges");
    }

    internal static async Task VerifyShapesAsync(Window window, ShapesWorkspace workspace, bool nativeInput)
    {
        var model = workspace.Model;
        var editor = workspace.GraphEditor;
        await WaitForAsync(() => editor.ActualWidth > 420 && editor.ActualHeight > Start.Y &&
            editor.ContainerFromItem(model.Shapes.First()) is ItemContainer { IsLoaded: true }, "Shapes canvas layout");
        await VerifyShapesGridAsync(workspace);
        VerifyShapesToolbars(workspace);
        var first = model.Shapes.First();
        var firstContainer = (ItemContainer)editor.ContainerFromItem(first);
        var initialConnections = model.Connections.ToArray();
        int count = model.Shapes.Count;
        Require(initialConnections.Length == 3 && count == 5 && model.Cursors.Count is >= 3 and <= 5,
            "The original scene must contain five shapes, three connections and the simulated cursors.");

        var expectedVisuals = new Dictionary<Type, Type>
        {
            [typeof(EllipseViewModel)] = typeof(Microsoft.UI.Xaml.Shapes.Ellipse),
            [typeof(RectangleViewModel)] = typeof(Microsoft.UI.Xaml.Shapes.Rectangle),
            [typeof(TriangleViewModel)] = typeof(Microsoft.UI.Xaml.Shapes.Polygon)
        };
        async Task VerifyVisual(DependencyObject container, ShapeViewModel shapeModel, string surface)
        {
            var visualHost = FindVisual<ShapeSurface>(container, candidate => ReferenceEquals(candidate.Shape, shapeModel));
            var presenter = FindVisual<ContentPresenter>(visualHost, candidate => candidate.Name == "ShapeVisual");
            await WaitForAsync(() => VisualTreeHelper.GetChildrenCount(presenter) > 0, $"Lay out {surface}");
            var visual = VisualTreeHelper.GetChild(presenter, 0);
            Require(visual.GetType() == expectedVisuals[shapeModel.GetType()],
                $"{shapeModel.GetType().Name} rendered as {visual.GetType().Name} on {surface}.");
            await WaitForAsync(() => visual is ShapeVisual { Fill: SolidColorBrush brush } && brush.Color == shapeModel.Color,
                $"Display the bound fill on {surface}");
        }

        var minimap = FindVisual<Minimap>(workspace, map => map.Name == "Map");
        var mapFrame = FindVisual<Border>(workspace, frame => frame.Name == "MapFrame");
        Require(mapFrame.ActualWidth == 300 && mapFrame.ActualHeight == 200 && mapFrame.Margin.Right == 20,
            "The minimap must use the original size and overlay margin.");
        var unselectedPort = FindVisual<Connector>(firstContainer, _ => true);
        var initialSelectedContainer = (ItemContainer)editor.ContainerFromItem(model.SelectedShapes.Single());
        var selectedPort = FindVisual<Connector>(initialSelectedContainer, _ => true);
        Require(unselectedPort.Opacity == 0 && !unselectedPort.IsHitTestVisible &&
            selectedPort.Opacity == 1 && selectedPort.IsHitTestVisible,
            "Only selected shapes must initially show their ports.");
        var initialStroke = FindVisual<StepConnection>(editor, _ => true).Stroke;
        Require(initialStroke is SolidColorBrush { Color: { R: 255, G: 255, B: 255 } } stroke &&
            Math.Abs(stroke.Opacity - 0.7) < 0.001,
            $"Expected the original translucent white stroke, got {(initialStroke as SolidColorBrush)?.Color} at {initialStroke?.Opacity} opacity.");
        foreach (var shapeModel in model.Shapes)
        {
            await WaitForAsync(() => editor.ContainerFromItem(shapeModel) is ItemContainer { IsLoaded: true } &&
                minimap.ContainerFromItem(shapeModel) is MinimapItem { IsLoaded: true }, "Realize both shape templates");
            await VerifyVisual((ItemContainer)editor.ContainerFromItem(shapeModel), shapeModel, "canvas");
            await VerifyVisual((MinimapItem)minimap.ContainerFromItem(shapeModel), shapeModel, "minimap");
        }
        Console.WriteLine("PASS Shapes: ellipse, rectangle and triangle on the canvas and minimap");
        await VerifyShapesPalettePlacementAsync(workspace, firstContainer);
        if (!nativeInput)
            return;

        var triangle = model.Shapes.OfType<TriangleViewModel>().Single();
        var triangleContainer = (ItemContainer)editor.ContainerFromItem(triangle);
        var originalViewport = editor.ViewportLocation;
        editor.BringIntoView(new Point(triangle.Location.X + triangle.Width / 2, triangle.Location.Y + triangle.Height / 2),
            animated: false);
        editor.Select(triangleContainer);
        var triangleToolbar = (DecoratorContainer)editor.DecoratorsHost!.ContainerFromItem(model.ShapeToolbar);
        var trianglePalette = FindVisual<ShapePalette>(triangleToolbar, _ => true);
        var triangleSwatch = trianglePalette.Children.OfType<Button>().First();
        var originalTriangleColor = triangle.Color;
        await WaitForAsync(() =>
        {
            editor.UpdateLayout();
            return trianglePalette.Visibility == Visibility.Visible && triangleSwatch.ActualWidth > 0 &&
                Math.Abs(trianglePalette.TransformToVisual(editor).TransformPoint(default).X -
                    triangleContainer.TransformToVisual(editor).TransformPoint(default).X) <= 1;
        }, "Arrange the palette at the newly selected triangle");
        var swatchCenter = new Point(triangleSwatch.ActualWidth / 2, triangleSwatch.ActualHeight / 2);
        var hitPoint = triangleSwatch.TransformToVisual(workspace).TransformPoint(swatchCenter);
        var swatchHits = VisualTreeHelper.FindElementsInHostCoordinates(hitPoint, workspace).ToArray();
        Require(swatchHits.Contains(triangleSwatch),
            $"The triangle swatch at {hitPoint} must receive hit testing: {string.Join(", ", swatchHits.Select(hit => hit.GetType().Name))}.");
        await NativePointer.ClickButtonAsync(window, NativePointer.ToScreen(window, triangleSwatch, swatchCenter),
            "triangle color swatch", () => triangle.Color != originalTriangleColor);
        Require(model.UndoRedo.Current?.Label == nameof(ShapeViewModel.Color), "Triangle color must be recorded in history.");
        await VerifyVisual(triangleContainer, triangle, "recolored canvas");
        await VerifyVisual((MinimapItem)minimap.ContainerFromItem(triangle), triangle, "recolored minimap");
        model.UndoCommand.Execute(null);
        Require(triangle.Color == originalTriangleColor, "Undo must restore the triangle's previous color.");
        model.RedoCommand.Execute(null);
        Require(triangle.Color != originalTriangleColor, "Redo must restore the selected swatch color.");
        model.UndoCommand.Execute(null);
        editor.ViewportLocation = originalViewport;
        Console.WriteLine("PASS Shapes: native triangle swatch click, updated fills and color Undo/Redo");

        model.SelectedShapes.Clear();
        await VerifyShapesCutAsync(window, workspace);
        await VerifyLongShapesConnectionAsync(window, workspace, first, triangle);
        model.UndoRedo.Clear();
        editor.DisableAutoPanning = true;
        model.CanvasToolbar.SelectedTool = CanvasTool.Rectangle;
        Require(ReferenceEquals(editor.ActualGestures, DrawingGesturesMappings.Instance), "The editor did not adopt the drawing gestures.");
        editor.Focus(FocusState.Programmatic);
        var pointerTrace = new List<string>();
        var tracePress = new PointerEventHandler((_, args) =>
        {
            var point = args.GetCurrentPoint(editor);
            pointerTrace.Add($"{args.OriginalSource.GetType().Name}/{point.Position}/{point.Properties.PointerUpdateKind}/{args.KeyModifiers}");
        });
        workspace.AddHandler(PointerPressedEvent, tracePress, true);
        try
        {
            await NativePointer.DragAsync(window, At(Start), At(End), middleButton: false,
                () => editor.IsDrawingShape, () => model.Shapes.Count == count + 1 &&
                Math.Abs(model.Shapes.Last().Width - Drawn.Width) <= 1, settleCursor: true);
        }
        catch (TimeoutException error)
        {
            var point = editor.TransformToVisual(workspace).TransformPoint(new Point(Start.X, Start.Y));
            string hits = string.Join(", ", VisualTreeHelper.FindElementsInHostCoordinates(point, workspace)
                .Select(element => element.GetType().Name));
            throw new InvalidOperationException($"Shapes drawing at {point} (screen {At(Start)}) hit {hits}. " +
                $"Pointer={string.Join(", ", pointerTrace)}; tool={model.CanvasToolbar.SelectedTool}; " +
                $"canvas={editor.RenderSize}, viewport={editor.ViewportLocation}, cursor={editor.MouseLocation}.", error);
        }
        finally
        {
            workspace.RemoveHandler(PointerPressedEvent, tracePress);
        }
        var shape = model.Shapes.Last();
        Require(shape is RectangleViewModel && ReferenceEquals(model.SelectedShapes.Single(), shape),
            "Drawing did not create and select a rectangle.");
        CheckGeometry(shape, Drawn, "Draw");
        Require(model.UndoRedo.Current?.Label == "Create shape", "Drawing must commit one create batch.");
        model.CanvasToolbar.SelectedTool = CanvasTool.None;
        Require(ReferenceEquals(editor.ActualGestures, model.CanvasToolbar.DefaultGestures), "The normal gesture profile was not restored.");
        Console.WriteLine("PASS Shapes: native reverse drawing, selection and registered history");

        await WaitForAsync(() => editor.ContainerFromItem(shape) is ItemContainer { IsLoaded: true } item &&
            FindVisualOrNull<Thumb>(item, handle => AutomationProperties.GetName(handle) == "Resize bottom right" &&
                handle.ActualWidth > 0) != null, "Selected shape and resize handles");
        var item = (ItemContainer)editor.ContainerFromItem(shape);
        var grip = FindVisual<Thumb>(item, element => AutomationProperties.GetName(element) == "Resize bottom right");
        var center = new Point(grip.ActualWidth / 2, grip.ActualHeight / 2);
        await NativePointer.DragAsync(window, NativePointer.ToScreen(window, grip, center),
            NativePointer.ToScreen(window, grip, new Point(center.X + Resize.X, center.Y + Resize.Y)),
            middleButton: false, () => grip.IsDragging, () => IsGeometry(shape, Resized), settleCursor: true);
        CheckGeometry(shape, Resized, "Resize");
        Require(model.UndoRedo.Current?.Label == "Resize shapes", "Resize must commit one item to history.");
        Console.WriteLine("PASS Shapes: native corner resize and grid snapping");

        var toolbarContainer = (DecoratorContainer)editor.DecoratorsHost!.ContainerFromItem(model.ShapeToolbar);
        var swatches = FindVisual<ShapePalette>(toolbarContainer, _ => true);
        Require(swatches.Visibility == Visibility.Visible && toolbarContainer.Location == model.ShapeToolbar.Location &&
            toolbarContainer.Location.Y < shape.Location.Y &&
            ReferenceEquals(model.ShapeToolbar.Shape, shape), "The color toolbar must follow the only selected shape.");
        Require(model.Cursors.All(cursor => editor.DecoratorsHost.ContainerFromItem(cursor) is DecoratorContainer),
            "Simulated cursors must use the dedicated decorator host.");
        var originalColor = shape.Color;
        var swatch = swatches.Children.OfType<Button>().First();
        await NativePointer.ClickButtonAsync(window, NativePointer.ToScreen(window, swatch,
            new Point(swatch.ActualWidth / 2, swatch.ActualHeight / 2)), "color swatch",
            () => shape.Color != originalColor);
        await WaitForAsync(() => shape.Color != originalColor && model.UndoRedo.Current?.Label == nameof(ShapeViewModel.Color),
            "The visible color decorator must use the tracked shape property");
        model.UndoCommand.Execute(null);
        Require(shape.Color == originalColor && model.UndoRedo.Current?.Label == "Resize shapes",
            "Color Undo must restore the original color as a separate edit.");
        Console.WriteLine("PASS Shapes: color toolbar, tracked color history and cursor decorators");

        var source = FindVisual<Connector>(firstContainer, candidate => ReferenceEquals(candidate.DataContext, first.BottomConnector));
        var target = FindVisual<Connector>(item, candidate => ReferenceEquals(candidate.DataContext, shape.LeftConnector));
        source.UpdateAnchor();
        target.UpdateAnchor();
        source.BeginConnecting();
        source.UpdatePendingConnection(target.Anchor);
        source.EndConnecting();
        await WaitForAsync(() => model.Connections.Count == 4, "A connector gesture must reach the Shapes connection command");
        var edge = model.Connections.Last();
        Require(ReferenceEquals(edge.Source, first.BottomConnector) && ReferenceEquals(edge.Target, shape.LeftConnector),
            "The new StepConnection must preserve both port identities.");
        await WaitForAsync(() => FindVisualOrNull<StepConnection>(editor, connection =>
            ReferenceEquals(connection.DataContext, edge) && connection.Source == edge.Source.Anchor &&
            connection.Target == edge.Target.Anchor) != null, "Connection route and anchor bindings");

        firstContainer.IsSelected = true;
        await WaitForAsync(() => model.SelectedShapes.Count == 2 && swatches.Visibility == Visibility.Collapsed,
            "A group selection must hide the color toolbar");
        var initialAnchor = edge.Target.Anchor;
        var handle = new Point(32, 32);
        var groupStart = NativePointer.ToScreen(window, firstContainer, handle);
        var dragThreshold = new Point(handle.X + NodifyEditor.MouseActionSuppressionThreshold + 4, handle.Y);
        var groupEnd = NativePointer.ToScreen(window, firstContainer, new Point(dragThreshold.X + Move.X + 2,
            dragThreshold.Y + Move.Y - 2));
        await NativePointer.DragGroupAsync(window, groupStart, NativePointer.ToScreen(window, firstContainer, dragThreshold),
            groupEnd, shift: false, () => firstContainer.PointerCaptures?.Count > 0, () => editor.IsDragging,
            () => firstContainer.IsPreviewingLocation || first.Location.X >= 129, settleCursor: true);
        await WaitForAsync(() => model.UndoRedo.Current?.Label == "Move shapes" && edge.Target.Anchor != initialAnchor,
            "A group drag must commit movement and refresh its edge anchors");
        CheckGeometry(shape, Moved, "Group move");
        CheckPoint(first.Location, 130, 35, "First shape after group move", 1);

        var undo = FindVisual<Button>(workspace, button => Equals(button.Content, "Undo"));
        var redo = FindVisual<Button>(workspace, button => Equals(button.Content, "Redo"));
        await Click(undo, () => IsGeometry(shape, Resized));
        CheckPoint(first.Location, 100, 50, "First shape after Undo", 1);
        Require(model.UndoRedo.Current?.Label == "Select shapes", "The group move must occupy one history entry.");
        CheckGraph();

        await Click(redo, () => IsGeometry(shape, Moved));
        CheckPoint(first.Location, 130, 35, "First shape after Redo", 1);
        CheckGraph();
        Require(!model.UndoRedo.CanRedo, "Redo must return to the latest history state.");

        model.UndoCommand.Execute(null);
        model.UndoCommand.Execute(null);
        Require(ReferenceEquals(model.SelectedShapes.Single(), shape), "Undo of group selection must restore the single shape.");
        model.UndoCommand.Execute(null);
        Require(initialConnections.SequenceEqual(model.Connections), "Undo of connection must restore the original topology.");
        model.UndoCommand.Execute(null);
        CheckGeometry(shape, Drawn, "Resize Undo");
        for (int step = 0; step < 4; step++)
            model.RedoCommand.Execute(null);
        CheckGeometry(shape, Moved, "Replay group");
        CheckGraph();
        model.DeleteSelectionCommand.Execute(null);
        Require(model.Shapes.Count == count - 1 && model.SelectedShapes.Count == 0 &&
            !model.Connections.Contains(edge), "Deleting a group must remove its incident edges and selections together.");
        model.UndoCommand.Execute(null);
        CheckGraph();
        CheckGeometry(shape, Moved, "Restore deleted group");
        Console.WriteLine("PASS Shapes: group movement, topology, selection and four ordered Undo/Redo entries");

        model.CanvasToolbar.SelectedTool = CanvasTool.Triangle;
        int previousCount = model.Shapes.Count;
        await NativePointer.DragAsync(window, At((240, 280)), At((270, 320)), false,
            () => editor.IsDrawingShape, () => model.Shapes.Count == previousCount + 1,
            () => NativePointer.PressKeyAsync(window, At((270, 320)), VIRTUAL_KEY.VK_ESCAPE, null,
                () => !editor.IsDrawingShape, "Cancel shape drawing"), settleCursor: true);
        Require(model.Shapes.Count == previousCount && model.UndoRedo.Current?.Label == "Move shapes",
            "Escape must discard the drawing preview without recording it.");
        var lockButton = FindVisual<Button>(workspace, button => AutomationProperties.GetName(button) == "Toggle canvas lock");
        await Click(lockButton, () => model.CanvasToolbar.Locked);
        Require(model.CanvasToolbar.SelectedTool == CanvasTool.None &&
            ReferenceEquals(editor.ActualGestures, LockedGestureMappings.Instance) &&
            !model.UndoCommand.CanExecute(null) && !shape.CanEdit,
            "The locked profile must disable drawing, edits and history commands.");
        var oldLocation = editor.ViewportLocation;
        await NativePointer.DragAsync(window, At((25, 30)), At((49, 56)), false,
            () => editor.IsPanning, () => editor.ViewportLocation != oldLocation, settleCursor: true);
        Require(model.Shapes.Count == previousCount && IsGeometry(shape, Moved), "Locked mode must pan without editing the graph.");
        Require(minimap.ViewportLocation == editor.ViewportLocation, "The minimap must follow native panning.");
        var fromMinimap = new Point(editor.ViewportLocation.X + 20, editor.ViewportLocation.Y + 15);
        minimap.ViewportLocation = fromMinimap;
        Require(editor.ViewportLocation == fromMinimap, "The viewport must accept a minimap change without a binding loop.");
        await Click(lockButton, () => !model.CanvasToolbar.Locked);
        Require(shape.CanEdit && model.UndoCommand.CanExecute(null), "Unlock must restore editing and history.");
        Console.WriteLine("PASS Shapes: canceled drawing, locked profile, pan and TwoWay minimap");
        return;

        System.Drawing.Point At((double X, double Y) point) => NativePointer.ToScreen(window, editor, new Point(point.X, point.Y));

        Task Click(Button button, Func<bool> completed) => NativePointer.ClickCalculatorAsync(window,
            NativePointer.ToScreen(window, button, new Point(button.ActualWidth / 2, button.ActualHeight / 2)), completed);

        void CheckGraph()
        {
            Require(model.SelectedShapes.Count == 2 && model.SelectedShapes.Contains(first) && model.SelectedShapes.Contains(shape),
                "Undo/Redo changed which shapes were selected.");
            Require(initialConnections.Append(edge).SequenceEqual(model.Connections) &&
                ReferenceEquals(edge, model.Connections.Last()), "Undo/Redo changed the connection identities or order.");
        }
    }

    private static bool IsGeometry(ShapeViewModel shape, (double X, double Y, double Width, double Height) expected) =>
        Math.Abs(shape.Location.X - expected.X) <= 1 && Math.Abs(shape.Location.Y - expected.Y) <= 1 &&
        Math.Abs(shape.Width - expected.Width) <= 1 && Math.Abs(shape.Height - expected.Height) <= 1;

    private static void CheckGeometry(ShapeViewModel shape, (double X, double Y, double Width, double Height) expected,
        string operation) =>
        Require(IsGeometry(shape, expected),
            $"{operation}: expected {expected}, got ({shape.Location.X}, {shape.Location.Y}, {shape.Width}, {shape.Height}).");
}

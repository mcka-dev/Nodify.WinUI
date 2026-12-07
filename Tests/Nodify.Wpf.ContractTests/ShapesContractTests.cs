using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Interop;
using System.Windows.Threading;
using Nodify.Shapes.Canvas;
using Nodify.Shapes.Canvas.UndoRedo;
using Nodify.Shapes.Controls;
using Xunit;
using static Nodify.ContractTests.ShapesScenario;

namespace Nodify.Wpf.ContractTests;

[Collection<WpfApplicationCollection>]
public sealed class ShapesContractTests(WpfApplicationFixture application)
{
    [Fact]
    public Task DrawResizeConnectAndMoveReplayTheSameGraphAndSelection() => application.Run(() =>
    {
        var canvas = new CanvasViewModel();
        canvas.SelectedShapes.Clear();
        canvas.UndoRedo.Clear();
        var first = canvas.Shapes.First();
        var initialConnections = canvas.Connections.ToArray();
        using var source = new HwndSource(new HwndSourceParameters("WPF Shapes contract")
        {
            Width = 1000, Height = 720, WindowStyle = 0
        });
        var editor = new NodifyEditor
        {
            ItemsSource = canvas.Shapes,
            SelectedItems = canvas.SelectedShapes,
            Connections = canvas.Connections,
            GridCellSize = 5,
            DisableAutoPanning = true,
            ItemsDragStartedCommand = canvas.MoveShapesStartedCommand,
            ItemsDragCompletedCommand = canvas.MoveShapesCompletedCommand
        };
        editor.SelectionChanged += (_, args) =>
        {
            var added = args.AddedItems.OfType<ShapeViewModel>().ToArray();
            var removed = args.RemovedItems.OfType<ShapeViewModel>().ToArray();
            if (added.Length == 0 && removed.Length == 0)
                return;
            using var batch = canvas.UndoRedo.Batch(added.Length > 0 ? "Select shapes" : "Deselect shapes");
            canvas.UndoRedo.Record(new DeselectShapesAction(removed, canvas));
            canvas.UndoRedo.Record(new SelectShapesAction(added, canvas));
        };
        editor.ItemsMoved += (_, args) =>
        {
            using var batch = canvas.UndoRedo.Batch("Move shapes");
            canvas.UndoRedo.Record(new MoveShapesAction(args.Items.Cast<ShapeViewModel>().ToArray(), args.Offset));
        };
        source.RootVisual = editor;
        Layout();
        canvas.CanvasToolbar.SelectedTool = CanvasTool.Rectangle;
        var shape = canvas.CanvasToolbar.CreateShapeAtLocation(new Point(Start.X, Start.Y));
        // These are the bounds produced by CanvasView's WPF mouse-move handler for this drag.
        shape.Location = new Point(Math.Min(Start.X, End.X), Math.Min(Start.Y, End.Y));
        shape.Width = Math.Abs(Start.X - End.X);
        shape.Height = Math.Abs(Start.Y - End.Y);
        canvas.CanvasToolbar.SelectedTool = CanvasTool.None;
        Layout();
        Assert.Equal(Drawn, Geometry(shape));
        Assert.Same(shape, Assert.Single(canvas.SelectedShapes));
        Assert.Equal("Create shape", canvas.UndoRedo.Current?.Label);

        var resizePanel = new ResizableContainer { MinWidth = 30, MinHeight = 30, GridCellSize = 5 };
        resizePanel.SetBinding(FrameworkElement.WidthProperty, new Binding(nameof(shape.Width)) { Source = shape, Mode = BindingMode.TwoWay });
        resizePanel.SetBinding(FrameworkElement.HeightProperty, new Binding(nameof(shape.Height)) { Source = shape, Mode = BindingMode.TwoWay });
        resizePanel.Measure(new Size(shape.Width, shape.Height));
        resizePanel.Arrange(new Rect(0, 0, shape.Width, shape.Height));
        resizePanel.ResizeStartedCommand = canvas.ResizeShapeStartedCommand;
        resizePanel.ResizeCompletedCommand = canvas.ResizeShapeCompletedCommand;
        var grip = new Resizer { Direction = ResizeDirections.BottomRight };
        resizePanel.RaiseEvent(new DragStartedEventArgs(0, 0) { RoutedEvent = Thumb.DragStartedEvent, Source = grip });
        resizePanel.RaiseEvent(new DragDeltaEventArgs(Resize.X, Resize.Y) { RoutedEvent = Thumb.DragDeltaEvent, Source = grip });
        resizePanel.RaiseEvent(new DragCompletedEventArgs(Resize.X, Resize.Y, false) { RoutedEvent = Thumb.DragCompletedEvent, Source = grip });
        Assert.Equal(Resized, Geometry(shape));
        Assert.Equal("Resize shapes", canvas.UndoRedo.Current?.Label);

        var connection = ((object)first.BottomConnector, (object)shape.LeftConnector);
        canvas.CreateConnectionCommand.Execute(connection);
        var edge = canvas.Connections.Last();
        Assert.Same(shape.LeftConnector, edge.Target);
        Assert.Same(first.BottomConnector, edge.Source);

        var firstContainer = BindContainer(first);
        BindContainer(shape);
        firstContainer.IsSelected = true;
        Assert.Equal(2, canvas.SelectedShapes.Count);
        firstContainer.BeginDragging();
        editor.UpdateDragging(new Vector(Move.X, Move.Y));
        editor.EndDragging();

        Assert.Equal("Move shapes", canvas.UndoRedo.Current?.Label);
        Assert.Equal(Moved, Geometry(shape));
        Assert.Equal(new Point(130, 35), first.Location);
        Assert.Equal(2, canvas.SelectedShapes.Count);
        Assert.Equal(initialConnections.Append(edge), canvas.Connections);

        canvas.UndoCommand.Execute(null);
        Assert.Equal("Select shapes", canvas.UndoRedo.Current?.Label);
        Assert.Equal(Resized, Geometry(shape));
        Assert.Equal(new Point(100, 50), first.Location);
        Assert.Equal(2, canvas.SelectedShapes.Count);
        Assert.Same(edge, canvas.Connections.Last());

        canvas.UndoCommand.Execute(null);
        Assert.Same(shape, Assert.Single(canvas.SelectedShapes));
        canvas.UndoCommand.Execute(null);
        Assert.Equal(initialConnections, canvas.Connections);
        canvas.UndoCommand.Execute(null);
        Assert.Equal(Drawn, Geometry(shape));

        for (int step = 0; step < 4; step++)
            canvas.RedoCommand.Execute(null);
        Assert.Equal(Moved, Geometry(shape));
        Assert.Equal(new Point(130, 35), first.Location);
        Assert.Equal(2, canvas.SelectedShapes.Count);
        Assert.Equal(initialConnections.Append(edge), canvas.Connections);
        Assert.False(canvas.UndoRedo.CanRedo);
        canvas.UndoRedo.Clear();

        ItemContainer BindContainer(ShapeViewModel model)
        {
            var container = Assert.IsType<ItemContainer>(editor.ItemContainerGenerator.ContainerFromItem(model));
            container.SetBinding(ItemContainer.LocationProperty, new Binding(nameof(model.Location)) { Source = model, Mode = BindingMode.TwoWay });
            return container;
        }

        void Layout()
        {
            editor.UpdateLayout();
            editor.Dispatcher.Invoke(() => { }, DispatcherPriority.Loaded);
            editor.UpdateLayout();
        }
    });

    private static (double, double, double, double) Geometry(ShapeViewModel shape) =>
        (shape.Location.X, shape.Location.Y, shape.Width, shape.Height);
}

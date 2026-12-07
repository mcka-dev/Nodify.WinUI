using CommunityToolkit.Mvvm.Input;
using Nodify.UndoRedo;
using Windows.Foundation;

namespace Nodify.Shapes.Canvas;

public class CanvasViewModel : ObservableObject
{
    private readonly NodifyObservableCollection<ShapeViewModel> _shapes = new();
    private ShapeViewModel[] _selectionBefore = [];
    private ShapeViewModel[]? _marqueeStart;
    private Dictionary<ShapeViewModel, Point>? _moveStart;
    public IReadOnlyCollection<ShapeViewModel> Shapes => _shapes;
    public NodifyObservableCollection<ShapeViewModel> SelectedShapes { get; } = new();
    public NodifyObservableCollection<ICanvasDecorator> Decorators { get; } = new();
    public NodifyObservableCollection<ConnectionViewModel> Connections { get; } = new();
    public NodifyObservableCollection<UserCursorViewModel> Cursors { get; } = new();
    public IActionsHistory UndoRedo { get; } = new ActionsHistory();
    public ShapeToolbarViewModel ShapeToolbar { get; } = new();
    public CanvasToolbarViewModel CanvasToolbar { get; }

    public IRelayCommand MoveShapesStartedCommand { get; }
    public IRelayCommand MoveShapesCompletedCommand { get; }
    public IRelayCommand SelectShapesStartedCommand { get; }
    public IRelayCommand SelectShapesCompletedCommand { get; }
    public IRelayCommand<(object? Source, object? Target)> CreateConnectionCommand { get; }
    public IRelayCommand<ConnectionViewModel> RemoveConnectionCommand { get; }
    public IRelayCommand DeleteSelectionCommand { get; }
    public IRelayCommand UndoCommand { get; }
    public IRelayCommand RedoCommand { get; }

    public CanvasViewModel()
    {
        CanvasToolbar = new CanvasToolbarViewModel(this);
        UndoCommand = new RelayCommand(UndoRedo.Undo, () => UndoRedo.CanUndo && !CanvasToolbar.Locked);
        RedoCommand = new RelayCommand(UndoRedo.Redo, () => UndoRedo.CanRedo && !CanvasToolbar.Locked);
        MoveShapesStartedCommand = new RelayCommand(() =>
        {
            _moveStart = SelectedShapes.ToDictionary(shape => shape, shape => shape.Location);
            ShapeToolbar.SetHidden(true);
        });
        MoveShapesCompletedCommand = new RelayCommand(() => ShapeToolbar.SetHidden(false));
        SelectShapesStartedCommand = new RelayCommand(() => _marqueeStart = _selectionBefore);
        SelectShapesCompletedCommand = new RelayCommand(CompleteSelection);
        CreateConnectionCommand = new RelayCommand<(object? Source, object? Target)>(pair =>
        {
            var edge = new ConnectionViewModel((ConnectorViewModel)pair.Source!, (ConnectorViewModel)pair.Target!);
            UndoRedo.ExecuteAction(new DelegateAction(() => Connections.Add(edge), () => Connections.Remove(edge), "Connect"));
        }, CanConnect);
        RemoveConnectionCommand = new RelayCommand<ConnectionViewModel>(edge => RemoveConnection(edge!),
            edge => !CanvasToolbar.Locked && edge != null && Connections.Contains(edge));
        DeleteSelectionCommand = new RelayCommand(DeleteSelection, () => !CanvasToolbar.Locked && SelectedShapes.Count != 0);

        UndoRedo.PropertyChanged += (_, _) => RefreshHistoryCommands();
        Connections.WhenAdded(edge =>
        {
            edge.Source.IsConnected = true;
            edge.Target.IsConnected = true;
        }).WhenRemoved(edge =>
        {
            RefreshConnector(edge.Source);
            RefreshConnector(edge.Target);
        });
        SelectedShapes.WhenAdded(shape => { shape.IsSelected = true; SelectionChanged(); })
            .WhenRemoved(shape => { shape.IsSelected = false; SelectionChanged(); })
            .WhenCleared(items =>
            {
                foreach (var shape in items)
                    shape.IsSelected = false;
                SelectionChanged();
            });

        Seed();
        _selectionBefore = SelectedShapes.ToArray();
        SelectedShapes.CollectionChanged += (_, _) => TrackSelection();
    }

    internal void SetEditingEnabled(bool enabled)
    {
        foreach (var shape in _shapes)
            shape.CanEdit = enabled;
        ShapeToolbar.SetEnabled(enabled);
        RefreshHistoryCommands();
        DeleteSelectionCommand.NotifyCanExecuteChanged();
        CreateConnectionCommand.NotifyCanExecuteChanged();
        RemoveConnectionCommand.NotifyCanExecuteChanged();
    }

    public void AddShape(ShapeViewModel shape) => UndoRedo.ExecuteAction(
        new DelegateAction(() => _shapes.Add(shape), () => _shapes.Remove(shape), "Add shape"));

    internal void BeginDrawing(ShapeViewModel shape) => _shapes.Add(shape);

    internal void FinishDrawing(ShapeViewModel shape, bool commit)
    {
        if (!commit)
        {
            _shapes.Remove(shape);
            return;
        }

        using var edit = UndoRedo.Batch("Create shape");
        UndoRedo.Record(() => _shapes.Add(shape), () => _shapes.Remove(shape), "Add shape");
        SelectShape(shape);
    }

    internal void SelectShape(ShapeViewModel shape)
    {
        SelectedShapes.Clear();
        SelectedShapes.Add(shape);
    }

    private void TrackSelection()
    {
        var previous = _selectionBefore;
        _selectionBefore = SelectedShapes.ToArray();
        if (_marqueeStart == null)
            RecordSelection(previous, _selectionBefore);
    }

    private void CompleteSelection()
    {
        var previous = _marqueeStart;
        _marqueeStart = null;
        if (previous != null)
            RecordSelection(previous, _selectionBefore);
    }

    private void RecordSelection(ShapeViewModel[] previous, ShapeViewModel[] current)
    {
        if (!previous.SequenceEqual(current))
        {
            string label = current.Except(previous).Any() ? "Select shapes" : "Deselect shapes";
            UndoRedo.Record(() => RestoreSelection(current), () => RestoreSelection(previous), label);
        }
    }

    private void RestoreSelection(ShapeViewModel[] selection)
    {
        SelectedShapes.Clear();
        SelectedShapes.AddRange(selection.Where(_shapes.Contains));
    }

    internal void RecordMove(IReadOnlyCollection<object?> items, Point offset)
    {
        var start = _moveStart;
        _moveStart = null;
        if (offset == default)
            return;

        var positions = items.OfType<ShapeViewModel>().Select(shape => (Shape: shape,
            Before: start != null && start.TryGetValue(shape, out var before)
                ? before : new Point(shape.Location.X - offset.X, shape.Location.Y - offset.Y),
            After: shape.Location)).ToArray();
        void SetPositions(bool replay)
        {
            foreach (var position in positions)
                position.Shape.Location = replay ? position.After : position.Before;
        }

        UndoRedo.Record(() => SetPositions(true), () => SetPositions(false), "Move shapes");
    }

    internal void RecordResize(ShapeViewModel shape, Rect previous, Rect current)
    {
        if (previous != current)
            UndoRedo.Record(() => shape.SetBounds(current), () => shape.SetBounds(previous), "Resize shapes");
    }

    public void DeleteSelection()
    {
        if (CanvasToolbar.Locked || SelectedShapes.Count == 0)
            return;

        using var edit = UndoRedo.Batch("Delete selection");
        var selected = SelectedShapes.ToArray();
        SelectedShapes.Clear();
        foreach (var edge in Connections.Where(edge => selected.Any(shape => shape.Owns(edge.Source) || shape.Owns(edge.Target))).ToArray())
            RemoveConnection(edge);

        foreach (var shape in selected.OrderByDescending(_shapes.IndexOf))
        {
            int index = _shapes.IndexOf(shape);
            UndoRedo.ExecuteAction(new DelegateAction(() => _shapes.Remove(shape), () => _shapes.Insert(index, shape), "Delete shape"));
        }
    }

    private bool CanConnect((object? Source, object? Target) pair) =>
        !CanvasToolbar.Locked && pair.Source is ConnectorViewModel source && pair.Target is ConnectorViewModel target &&
        source != target && !Connections.Contains(new ConnectionViewModel(source, target));

    private void RemoveConnection(ConnectionViewModel edge)
    {
        int index = Connections.IndexOf(edge);
        if (index >= 0)
            UndoRedo.ExecuteAction(new DelegateAction(() => Connections.RemoveAt(index),
                () => Connections.Insert(index, edge), "Disconnect"));
    }

    private void RefreshConnector(ConnectorViewModel connector) =>
        connector.IsConnected = Connections.Any(edge => edge.Source == connector || edge.Target == connector);

    private void SelectionChanged()
    {
        ShapeToolbar.Shape = SelectedShapes.Count == 1 ? SelectedShapes[0] : null;
        DeleteSelectionCommand.NotifyCanExecuteChanged();
    }

    private void RefreshHistoryCommands()
    {
        UndoCommand.NotifyCanExecuteChanged();
        RedoCommand.NotifyCanExecuteChanged();
    }

    private void Seed()
    {
        var ellipse = Place(new EllipseViewModel(UndoRedo), 100, 50);
        var rectangle = Place(new RectangleViewModel(UndoRedo), 400, 100);
        var lowerEllipse = Place(new EllipseViewModel(UndoRedo), 100, 250);
        var lowerRectangle = Place(new RectangleViewModel(UndoRedo), 450, 400);
        var triangle = Place(new TriangleViewModel(UndoRedo), 800, 200);

        Connections.Add(new ConnectionViewModel(ellipse.RightConnector, rectangle.LeftConnector));
        Connections.Add(new ConnectionViewModel(lowerEllipse.BottomConnector, lowerRectangle.TopConnector));
        Connections.Add(new ConnectionViewModel(rectangle.RightConnector, lowerRectangle.RightConnector));
        SelectedShapes.Add(triangle);

        Decorators.Add(ShapeToolbar);
        int count = Random.Shared.Next(3, 6);
        for (int index = 0; index < count; index++)
        {
            var cursor = new UserCursorViewModel
            {
                Name = $"User {index + 1}",
                Color = ShapeViewModel.Colors[Random.Shared.Next(ShapeViewModel.Colors.Count)],
                Location = new Point(Random.Shared.Next(1000), Random.Shared.Next(1000))
            };
            Cursors.Add(cursor);
            Decorators.Add(cursor);
        }

        ShapeViewModel Place(ShapeViewModel shape, double x, double y)
        {
            shape.SetBounds(new Rect(x, y, 150, 150));
            _shapes.Add(shape);
            return shape;
        }
    }
}

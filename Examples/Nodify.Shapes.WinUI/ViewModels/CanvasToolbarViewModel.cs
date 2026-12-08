using CommunityToolkit.Mvvm.Input;
using Nodify.Interactivity;
using Windows.Foundation;

namespace Nodify.Shapes.Canvas;

public class CanvasToolbarViewModel : ObservableObject
{
    public static readonly CanvasTool[] AvailableTools = Enum.GetValues<CanvasTool>();
    private bool _locked;
    private CanvasTool _selectedTool;

    public CanvasToolbarViewModel(CanvasViewModel canvas)
    {
        Canvas = canvas;
        DefaultGestures.Apply(EditorGestures.Mappings);
        ToggleLockCommand = new RelayCommand(() => Locked = !Locked);
    }

    public CanvasViewModel Canvas { get; }
    public bool CanSelectTool => !Locked;
    public IRelayCommand ToggleLockCommand { get; }
    public EditorGestures DefaultGestures { get; } = new();
    public EditorGestures Gestures => Locked ? LockedGestureMappings.Instance
        : SelectedTool == CanvasTool.None ? DefaultGestures : DrawingGesturesMappings.Instance;

    public bool Locked
    {
        get => _locked;
        set
        {
            if (!SetProperty(ref _locked, value))
                return;
            if (value)
                SelectedTool = CanvasTool.None;
            Canvas.SetEditingEnabled(!value);
            OnPropertyChanged(nameof(CanSelectTool));
            OnPropertyChanged(nameof(Gestures));
        }
    }

    public CanvasTool SelectedTool
    {
        get => _selectedTool;
        set
        {
            if (!SetProperty(ref _selectedTool, Locked ? CanvasTool.None : value))
                return;

            OnPropertyChanged(nameof(SelectedToolIndex));
            OnPropertyChanged(nameof(Gestures));
        }
    }

    public int SelectedToolIndex
    {
        get => (int)SelectedTool;
        set
        {
            if ((uint)value < (uint)AvailableTools.Length)
                SelectedTool = AvailableTools[value];
        }
    }

    public ShapeViewModel CreateShapeAtLocation(Point location)
    {
        var shape = NewShape(location);
        using var edit = Canvas.UndoRedo.Batch("Create shape");
        Canvas.AddShape(shape);
        Canvas.SelectShape(shape);
        return shape;
    }

    internal ShapeViewModel NewShape(Point location)
    {
        ShapeViewModel shape = SelectedTool switch
        {
            CanvasTool.Ellipse => new EllipseViewModel(Canvas.UndoRedo, "Double click to edit"),
            CanvasTool.Rectangle => new RectangleViewModel(Canvas.UndoRedo, "Double click to edit"),
            CanvasTool.Triangle => new TriangleViewModel(Canvas.UndoRedo, "Double click to edit"),
            _ => throw new InvalidOperationException("Select a shape tool before drawing.")
        };
        shape.Location = location;
        return shape;
    }
}

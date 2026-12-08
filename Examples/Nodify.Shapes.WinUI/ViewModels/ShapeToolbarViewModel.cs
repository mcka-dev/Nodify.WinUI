using CommunityToolkit.Mvvm.Input;
using System.ComponentModel;
using Windows.Foundation;
using Windows.UI;

namespace Nodify.Shapes.Canvas;

public class ShapeToolbarViewModel : ObservableObject, ICanvasDecorator
{
    private const double PaletteGap = 4;
    private double _paletteHeight;
    private ShapeViewModel? _shape;
    private double _viewportTop;
    private double _zoom = 1;
    private Point _location;
    private bool _hidden;
    private bool _enabled = true;

    public ShapeToolbarViewModel()
    {
        SetColorCommand = new RelayCommand<Color>(color => _shape!.Color = color, _ => IsVisible && _enabled);
        Palette = ShapeViewModel.Colors;
    }

    public ShapeViewModel? Shape
    {
        get => _shape;
        internal set
        {
            if (ReferenceEquals(_shape, value))
                return;

            if (_shape != null)
                _shape.PropertyChanged -= OnShapeChanged;
            SetProperty(ref _shape, value);
            if (value != null)
            {
                value.PropertyChanged += OnShapeChanged;
                UpdateLocation();
            }

            Refresh();
        }
    }

    public Point Location { get => _location; set => SetProperty(ref _location, value); }
    public IReadOnlyList<Color> Palette { get; }
    public IRelayCommand<Color> SetColorCommand { get; }
    public bool IsVisible => _shape != null && !_hidden;

    internal void SetHidden(bool hidden)
    {
        _hidden = hidden;
        Refresh();
    }

    internal void SetEnabled(bool enabled)
    {
        _enabled = enabled;
        Refresh();
    }

    internal void UpdateViewport(double top, double zoom)
    {
        if (_viewportTop == top && _zoom == zoom)
            return;
        _viewportTop = top;
        _zoom = zoom;
        UpdateLocation();
    }

    internal void UpdateHeight(double height)
    {
        if (height <= 0 || _paletteHeight == height)
            return;

        _paletteHeight = height;
        UpdateLocation();
    }

    private void OnShapeChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName is nameof(ShapeViewModel.Location) or nameof(ShapeViewModel.Height))
            UpdateLocation();
    }

    private void UpdateLocation()
    {
        if (_shape is not { } shape)
            return;
        var point = shape.Location;
        // Move the entire decorator so its interactive layout follows the palette.
        double above = point.Y - (_paletteHeight + PaletteGap) / _zoom;
        double y = above >= _viewportTop ? above : point.Y + shape.Height + PaletteGap / _zoom;
        Location = new Point(point.X, y);
    }

    private void Refresh()
    {
        OnPropertyChanged(nameof(IsVisible));
        SetColorCommand.NotifyCanExecuteChanged();
    }
}

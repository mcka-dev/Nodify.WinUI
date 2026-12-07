using CommunityToolkit.Mvvm.Input;
using System.ComponentModel;
using Windows.Foundation;
using Windows.UI;

namespace Nodify.Shapes.Canvas;

public class ShapeToolbarViewModel : ObservableObject, ICanvasDecorator
{
    private ShapeViewModel? _shape;
    private Point _location;
    private bool _hidden;
    private bool _enabled = true;

    public ShapeToolbarViewModel()
    {
        SetColorCommand = new RelayCommand<Color>(color => _shape!.Color = color, _ => IsVisible);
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
                Location = value.Location;
            }

            Refresh();
        }
    }

    public Point Location { get => _location; set => SetProperty(ref _location, value); }
    public IReadOnlyList<Color> Palette { get; }
    public IRelayCommand<Color> SetColorCommand { get; }
    public bool IsVisible => _shape != null && _enabled && !_hidden;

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

    private void OnShapeChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(ShapeViewModel.Location) && _shape != null)
            Location = _shape.Location;
    }

    private void Refresh()
    {
        OnPropertyChanged(nameof(IsVisible));
        SetColorCommand.NotifyCanExecuteChanged();
    }
}

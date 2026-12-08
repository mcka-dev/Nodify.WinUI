using Windows.Foundation;
using Windows.UI;

namespace Nodify.Shapes.Canvas;

public class UserCursorViewModel : ObservableObject, ICanvasDecorator
{
    private Point _location;

    public Point Location { get => _location; set => SetProperty(ref _location, value); }
    public string? Name { get; init; }
    public string Initial => Name is { Length: > 0 } ? Name[..1] : string.Empty;
    public Color Color { get; init; }
}

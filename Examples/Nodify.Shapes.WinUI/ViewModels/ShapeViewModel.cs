using Nodify.UndoRedo;
using Windows.Foundation;
using Windows.UI;

namespace Nodify.Shapes.Canvas;

public abstract class ShapeViewModel : Undoable
{
    protected ShapeViewModel(IActionsHistory history, Color color, string text) : base(history)
    {
        _color = color;
        _text = text;
        RecordProperty(nameof(Color));
        RecordProperty(nameof(Text));
    }

    public static readonly IReadOnlyList<Color> Colors = new Color[]
    {
        Color.FromArgb(255, 207, 76, 44),
        Color.FromArgb(255, 234, 156, 65),
        Color.FromArgb(255, 235, 195, 71),
        Color.FromArgb(255, 67, 141, 87),
        Color.FromArgb(255, 63, 138, 226),
        Color.FromArgb(255, 128, 61, 236)
    };

    private Point _location;
    private double _width;
    private double _height;
    private Color _color;
    private string? _text;
    private bool _canEdit = true;
    private bool _isSelected;

    public Point Location { get => _location; set => SetProperty(ref _location, value); }
    public double Width { get => _width; set => SetProperty(ref _width, value); }
    public double Height { get => _height; set => SetProperty(ref _height, value); }
    public string? Text { get => _text; set => SetProperty(ref _text, value); }

    public Color Color
    {
        get => _color;
        set
        {
            if (SetProperty(ref _color, value))
                OnPropertyChanged(nameof(BorderColor));
        }
    }

    public Color BorderColor => Color.FromArgb(Color.A, Lighten(Color.R), Lighten(Color.G), Lighten(Color.B));

    public bool CanEdit { get => _canEdit; internal set => SetProperty(ref _canEdit, value); }
    public bool IsSelected { get => _isSelected; internal set => SetProperty(ref _isSelected, value); }

    public ConnectorViewModel LeftConnector { get; } = new(ConnectorPosition.Left);
    public ConnectorViewModel RightConnector { get; } = new(ConnectorPosition.Right);
    public ConnectorViewModel TopConnector { get; } = new(ConnectorPosition.Top);
    public ConnectorViewModel BottomConnector { get; } = new(ConnectorPosition.Bottom);

    internal Rect Bounds => new(Location.X, Location.Y, Width, Height);

    internal void SetBounds(Rect value)
    {
        Location = new Point(value.X, value.Y);
        Width = value.Width;
        Height = value.Height;
    }

    internal bool Owns(ConnectorViewModel port) =>
        port == LeftConnector || port == RightConnector || port == TopConnector || port == BottomConnector;

    private static byte Lighten(byte component)
    {
        double srgb = component / 255d;
        double linear = srgb <= 0.04045 ? srgb / 12.92 : Math.Pow((srgb + 0.055) / 1.055, 2.4);
        linear = Math.Min(1, linear * 1.5);
        double result = linear <= 0.0031308 ? 12.92 * linear : 1.055 * Math.Pow(linear, 1 / 2.4) - 0.055;
        return (byte)Math.Round(result * 255);
    }
}

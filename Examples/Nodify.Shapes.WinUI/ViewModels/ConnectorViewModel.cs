using Windows.Foundation;

namespace Nodify.Shapes.Canvas;

public sealed class ConnectorViewModel(ConnectorPosition position) : ObservableObject
{
    private Point _anchor;
    private bool _isConnected;
    public Point Anchor { get => _anchor; set => SetProperty(ref _anchor, value); }
    public bool IsConnected { get => _isConnected; internal set => SetProperty(ref _isConnected, value); }
    public ConnectorPosition Position { get; } = position;
}

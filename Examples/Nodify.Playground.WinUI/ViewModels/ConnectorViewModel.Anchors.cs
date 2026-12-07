namespace Nodify.Playground;

public partial class ConnectorViewModel
{
    private Point? _previewAnchor;
    internal Point? PreviewAnchor
    {
        get => _previewAnchor;
        set
        {
            if (SetProperty(ref _previewAnchor, value))
                OnPropertyChanged(nameof(DisplayAnchor));
        }
    }

    public Point DisplayAnchor => PreviewAnchor ?? Anchor;

    public ConnectorPosition Position => (Node.Orientation, Flow) switch
    {
        (Orientation.Vertical, ConnectorFlow.Input) => ConnectorPosition.Top,
        (Orientation.Vertical, ConnectorFlow.Output) => ConnectorPosition.Bottom,
        (_, ConnectorFlow.Input) => ConnectorPosition.Left,
        _ => ConnectorPosition.Right
    };

    partial void OnAnchorChanged()
    {
        if (PreviewAnchor is null)
            OnPropertyChanged(nameof(DisplayAnchor));
    }
}

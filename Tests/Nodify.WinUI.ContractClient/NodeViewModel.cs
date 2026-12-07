using CommunityToolkit.Mvvm.ComponentModel;
using Windows.Foundation;

namespace ContractClient;

public sealed class NodeViewModel : ObservableObject
{
    private Point _location;

    public Point Location
    {
        get => _location;
        set => SetProperty(ref _location, value);
    }
}

using CommunityToolkit.Mvvm.ComponentModel;
using Windows.Foundation;

namespace ScenarioConsumer.WinUI;

public sealed class ScenarioCard(int id, Point location) : ObservableObject
{
    public int Id { get; } = id;
    public string Name => $"Scenario {Id}";
    private Point _location = location;
    public Point Location
    {
        get => _location;
        set => SetProperty(ref _location, value);
    }
}

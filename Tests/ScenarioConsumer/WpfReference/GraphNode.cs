using CommunityToolkit.Mvvm.ComponentModel;
using System.Windows;
using ScenarioConsumer;

namespace ScenarioConsumer.WpfReference;

// Only the card position and dimensions are needed by the WPF scenario.
internal sealed class GraphNode(Point location) : ObservableObject
{
    internal const double Width = ScenarioCases.CardWidth;
    internal const double Height = ScenarioCases.CardHeight;
    private Point _location = location;
    public Point Location
    {
        get => _location;
        set => SetProperty(ref _location, value);
    }
}

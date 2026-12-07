using System.Collections.ObjectModel;
using Windows.Foundation;

namespace ContractClient;

public sealed class TemplateProbeModel(string edge, Point location)
{
    public ObservableCollection<NodeViewModel> Nodes { get; } = [new() { Location = location }];
    public ObservableCollection<string> Edges { get; } = [edge];
    public ObservableCollection<string> SelectedEdges { get; } = [edge];
}

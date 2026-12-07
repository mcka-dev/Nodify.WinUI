using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Nodify.Playground.WinUI;

public sealed partial class PlaygroundViewModel : ObservableObject
{
    [ObservableProperty]
    public partial NodifyEditorViewModel Graph { get; private set; }

    [ObservableProperty]
    public partial string SettingsFilter { get; set; }

    [ObservableProperty]
    public partial int ConnectionStyle { get; set; }

    [ObservableProperty]
    public partial bool AlternateNodeTemplate { get; set; }

    [ObservableProperty]
    public partial bool DisplayConnectionsOnTop { get; set; }

    [ObservableProperty]
    public partial bool StickyConnections { get; set; }

    [ObservableProperty]
    public partial bool SnapRetarget { get; set; }

    [ObservableProperty]
    public partial bool ShowMinimap { get; set; }

    [ObservableProperty]
    public partial bool ShowFrameRate { get; set; }

    [ObservableProperty]
    public partial string FrameRateText { get; private set; }

    [ObservableProperty]
    public partial bool CustomPorts { get; set; }

    [ObservableProperty]
    public partial bool ConnectGeneratedNodes { get; set; }

    [ObservableProperty]
    public partial double NodeCount { get; set; }

    [ObservableProperty]
    public partial string GraphSummary { get; private set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ResetCommand), nameof(GenerateCommand), nameof(PerformanceCommand), nameof(LoadFixtureCommand))]
    public partial bool IsLoading { get; private set; }

    public PlaygroundViewModel()
    {
        SettingsFilter = string.Empty;
        GraphSummary = string.Empty;
        FrameRateText = string.Empty;
        SnapRetarget = true;
        CustomPorts = true;
        ConnectGeneratedNodes = true;
        NodeCount = 40;
        Graph = PlaygroundGraphs.CreateExample();
    }

    internal void UpdateFrameRate(int fps) => FrameRateText = fps > 0 ? $"{fps} FPS" : string.Empty;

    partial void OnGraphChanged(NodifyEditorViewModel oldValue, NodifyEditorViewModel newValue)
    {
        if (oldValue != null)
        {
            oldValue.Nodes.CollectionChanged -= OnGraphCollectionChanged;
            oldValue.Connections.CollectionChanged -= OnGraphCollectionChanged;
            oldValue.SelectedNodes.CollectionChanged -= OnSelectionChanged;
            oldValue.SelectedConnections.CollectionChanged -= OnSelectionChanged;
        }
        TrackGraph(newValue);
    }

    [RelayCommand(CanExecute = nameof(CanReplaceGraph))]
    private void Reset() => Graph = PlaygroundGraphs.CreateExample();

    [RelayCommand(CanExecute = nameof(CanReplaceGraph))]
    private Task GenerateAsync() => GenerateGraphAsync(performance: false);

    [RelayCommand(CanExecute = nameof(CanReplaceGraph))]
    private Task PerformanceAsync() => GenerateGraphAsync(performance: true);

    [RelayCommand(CanExecute = nameof(CanReplaceGraph))]
    private Task LoadFixtureAsync() => ReplaceGraphAsync(PlaygroundLoadFixture.Load);

    [RelayCommand]
    private void ConnectNodes() => PlaygroundGraphs.Connect(Graph, Random.Shared);

    [RelayCommand]
    private void ClearConnections() => Graph.Connections.Clear();

    [RelayCommand(CanExecute = nameof(CanComment))]
    private void CommentSelection() => Graph.CommentSelectionCommand.Execute(null);

    [RelayCommand(CanExecute = nameof(CanDelete))]
    private void DeleteSelection() => Graph.DeleteSelectionCommand.Execute(null);

    private bool CanReplaceGraph() => !IsLoading;
    private bool CanComment() => Graph.CommentSelectionCommand.CanExecute(null);
    private bool CanDelete() => Graph.DeleteSelectionCommand.CanExecute(null);

    private Task GenerateGraphAsync(bool performance)
    {
        uint count = double.IsFinite(NodeCount) ? (uint)Math.Clamp(NodeCount, 2, 5000) : 40;
        var (connect, customPorts) = (ConnectGeneratedNodes, CustomPorts);
        return ReplaceGraphAsync(() => PlaygroundGraphs.Generate(count, Random.Shared.Next(), performance, connect, customPorts));
    }

    private async Task ReplaceGraphAsync(Func<NodifyEditorViewModel> load)
    {
        if (IsLoading)
            return;

        IsLoading = true;
        try
        {
            Graph = await Task.Run(load);
        }
        finally
        {
            IsLoading = false;
        }
    }

    private void TrackGraph(NodifyEditorViewModel graph)
    {
        graph.Nodes.CollectionChanged += OnGraphCollectionChanged;
        graph.Connections.CollectionChanged += OnGraphCollectionChanged;
        graph.SelectedNodes.CollectionChanged += OnSelectionChanged;
        graph.SelectedConnections.CollectionChanged += OnSelectionChanged;
        UpdateSummary();
        UpdateCommands();
    }

    private void OnGraphCollectionChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs args) =>
        UpdateSummary();

    private void OnSelectionChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs args) =>
        UpdateCommands();

    private void UpdateSummary() => GraphSummary = $"{Graph.Nodes.Count:N0} nodes · {Graph.Connections.Count:N0} connections";

    private void UpdateCommands()
    {
        CommentSelectionCommand.NotifyCanExecuteChanged();
        DeleteSelectionCommand.NotifyCanExecuteChanged();
    }
}

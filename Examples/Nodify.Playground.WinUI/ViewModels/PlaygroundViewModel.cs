using System.Collections.Specialized;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Dispatching;
using Nodify.Playground;

namespace Nodify.Playground.WinUI;

public sealed partial class PlaygroundViewModel : ObservableObject
{
    private const int MaximumNodes = 5000;
    private const int PublishBatchSize = 64;

    public PlaygroundEditorSettings EditorSettings { get; } = new();

    [ObservableProperty]
    public partial NodifyEditorViewModel Graph { get; private set; }

    [ObservableProperty]
    public partial string SettingsFilter { get; set; } = string.Empty;

    [ObservableProperty]
    public partial int ConnectionStyle { get; set; }

    [ObservableProperty]
    public partial bool AlternateNodeTemplate { get; set; }

    [ObservableProperty]
    public partial bool DisplayConnectionsOnTop { get; set; }

    [ObservableProperty]
    public partial bool StickyConnections { get; set; }

    [ObservableProperty]
    public partial bool SnapRetarget { get; set; } = true;

    [ObservableProperty]
    public partial bool ShowMinimap { get; set; } = true;

    [ObservableProperty]
    public partial bool ShowGridLines { get; set; } = true;

    [ObservableProperty]
    public partial bool ShowFrameRate { get; set; }

    [ObservableProperty]
    public partial string FrameRateText { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial bool CustomPorts { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ConnectNodesText))]
    public partial bool ConnectGeneratedNodes { get; set; } = true;

    [ObservableProperty]
    public partial bool AsyncLoading { get; set; } = true;

    [ObservableProperty]
    public partial double MinNodes { get; set; } = 10;

    [ObservableProperty]
    public partial double MaxNodes { get; set; } = 100;

    [ObservableProperty]
    public partial double MinConnectors { get; set; }

    [ObservableProperty]
    public partial double MaxConnectors { get; set; } = 4;

    [ObservableProperty]
    public partial double PerformanceTestNodes { get; set; } = 1000;

    [ObservableProperty]
    public partial string GraphSummary { get; private set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsGraphReady))]
    [NotifyCanExecuteChangedFor(nameof(ResetCommand), nameof(GenerateCommand), nameof(PerformanceCommand),
        nameof(LoadFixtureCommand), nameof(LoadStarterGraphCommand), nameof(ToggleConnectionsCommand), nameof(CommentSelectionCommand), nameof(DeleteSelectionCommand))]
    public partial bool IsLoading { get; private set; }

    public bool IsGraphReady => !IsLoading;
    public string ConnectNodesText => ConnectGeneratedNodes ? "Connect nodes" : "Disconnect nodes";

    public PlaygroundViewModel()
    {
        Graph = new NodifyEditorViewModel();
    }

    internal void UpdateFrameRate(int fps) => FrameRateText = fps > 0 ? $"{fps} FPS" : string.Empty;

    partial void OnMinNodesChanged(double value) => KeepRange(value, MaxNodes, maximum => MaxNodes = maximum);
    partial void OnMaxNodesChanged(double value) => KeepRange(MinNodes, value, maximum => MaxNodes = maximum);
    partial void OnMinConnectorsChanged(double value) => KeepRange(value, MaxConnectors, maximum => MaxConnectors = maximum);
    partial void OnMaxConnectorsChanged(double value) => KeepRange(MinConnectors, value, maximum => MaxConnectors = maximum);

    private static void KeepRange(double min, double max, Action<double> setMax)
    {
        if (max < min)
            setMax(min);
    }

    partial void OnGraphChanged(NodifyEditorViewModel oldValue, NodifyEditorViewModel newValue)
    {
        if (oldValue != null)
        {
            oldValue.Nodes.CollectionChanged -= OnGraphCollectionChanged;
            oldValue.Connections.CollectionChanged -= OnGraphCollectionChanged;
            oldValue.SelectedNodes.CollectionChanged -= OnSelectionChanged;
            oldValue.SelectedConnections.CollectionChanged -= OnSelectionChanged;
        }

        newValue.PendingConnection.Settings = EditorSettings;
        newValue.Nodes.CollectionChanged += OnGraphCollectionChanged;
        newValue.Connections.CollectionChanged += OnGraphCollectionChanged;
        newValue.SelectedNodes.CollectionChanged += OnSelectionChanged;
        newValue.SelectedConnections.CollectionChanged += OnSelectionChanged;
        UpdateSummary();
        UpdateCommands();
    }

    [RelayCommand(CanExecute = nameof(CanReplaceGraph))]
    private void Reset()
    {
        ClearGraph();
        EditorSettings.ViewportLocation = default;
        EditorSettings.Zoom = 1;
    }

    [RelayCommand(CanExecute = nameof(CanReplaceGraph))]
    private void LoadStarterGraph() => Graph = PlaygroundGraphs.CreateExample();

    [RelayCommand(CanExecute = nameof(CanReplaceGraph))]
    private Task GenerateAsync() => GenerateGraphAsync(performance: false);

    [RelayCommand(CanExecute = nameof(CanReplaceGraph))]
    private Task PerformanceAsync() => GenerateGraphAsync(performance: true);

    [RelayCommand(CanExecute = nameof(CanReplaceGraph))]
    private Task LoadFixtureAsync() => RunGraphOperationAsync(async () => Graph = await Task.Run(PlaygroundLoadFixture.Load));

    [RelayCommand(CanExecute = nameof(CanReplaceGraph))]
    private Task ToggleConnectionsAsync() => RunGraphOperationAsync(async () =>
    {
        if (!ConnectGeneratedNodes)
        {
            Graph.SelectedConnections.Clear();
            Graph.Connections.Clear();
            return;
        }

        bool incremental = AsyncLoading;
        var nodes = Graph.Nodes.ToArray();
        var random = new Random(Random.Shared.Next());
        var edges = incremental
            ? await Task.Run(() => RandomNodesGenerator.GenerateConnections(nodes, random))
            : RandomNodesGenerator.GenerateConnections(nodes, random);
        await PublishAsync(edges, AddConnection, incremental);
    });

    [RelayCommand(CanExecute = nameof(CanComment))]
    private void CommentSelection() => Graph.CommentSelectionCommand.Execute(null);

    [RelayCommand(CanExecute = nameof(CanDelete))]
    private void DeleteSelection() => Graph.DeleteSelectionCommand.Execute(null);

    private bool CanReplaceGraph() => !IsLoading;
    private bool CanComment() => !IsLoading && Graph.CommentSelectionCommand.CanExecute(null);
    private bool CanDelete() => !IsLoading && Graph.DeleteSelectionCommand.CanExecute(null);

    private Task GenerateGraphAsync(bool performance) => RunGraphOperationAsync(async () =>
    {
        bool incremental = AsyncLoading;
        bool connect = ConnectGeneratedNodes;
        uint min = performance ? Count(PerformanceTestNodes, 1000, MaximumNodes) : Count(MinNodes, 10, MaximumNodes) / 2;
        uint max = performance ? min : Math.Max(min, Count(MaxNodes, 100, MaximumNodes) / 2);
        uint minPorts = Count(MinConnectors, 0, int.MaxValue - 1);
        uint maxPorts = Math.Max(minPorts, Count(MaxConnectors, 4, int.MaxValue - 1));
        var settings = new NodesGeneratorSettings(min, new Random(Random.Shared.Next()))
        {
            MaxNodesCount = max,
            MinInputCount = minPorts,
            MaxInputCount = maxPorts,
            MinOutputCount = minPorts,
            MaxOutputCount = maxPorts,
            GridSnap = EditorSettings.GridCellSize,
            UseCustomConnectors = CustomPorts
        };

        var (nodes, edges) = incremental ? await Task.Run(Generate) : Generate();
        ClearGraph();
        await PublishAsync(nodes, Graph.Nodes.Add, incremental);
        await PublishAsync(edges, AddConnection, incremental);

        (List<NodeViewModel>, List<ConnectionViewModel>) Generate()
        {
            var generated = PlaygroundGraphs.GenerateNodes(settings, performance);
            return (generated, connect ? RandomNodesGenerator.GenerateConnections(generated, settings.Random) : []);
        }
    });

    private static uint Count(double value, uint fallback, int maximum) =>
        double.IsFinite(value) ? (uint)Math.Clamp(value, 0, maximum) : fallback;

    private async Task RunGraphOperationAsync(Func<Task> operation)
    {
        if (IsLoading)
            return;

        IsLoading = true;
        try
        {
            await operation();
        }
        finally
        {
            IsLoading = false;
            UpdateSummary();
        }
    }

    private void ClearGraph()
    {
        Graph.SelectedConnections.Clear();
        Graph.SelectedNodes.Clear();
        Graph.Nodes.Clear();
    }

    private void AddConnection(ConnectionViewModel edge) => Graph.Schema.TryAddConnection(edge.Input, edge.Output);

    private async Task PublishAsync<T>(IReadOnlyList<T> items, Action<T> add, bool incremental)
    {
        var dispatcher = incremental ? DispatcherQueue.GetForCurrentThread() : null;
        for (int i = 0; i < items.Count; i++)
        {
            add(items[i]);
            if (dispatcher != null && (i + 1) % PublishBatchSize == 0 && i + 1 < items.Count)
            {
                UpdateSummary();
                var nextBatch = new TaskCompletionSource();
                if (dispatcher.TryEnqueue(DispatcherQueuePriority.Low, nextBatch.SetResult))
                    await nextBatch.Task;
            }
        }
    }

    private void OnGraphCollectionChanged(object? sender, NotifyCollectionChangedEventArgs args)
    {
        if (!IsLoading)
            UpdateSummary();
    }

    private void OnSelectionChanged(object? sender, NotifyCollectionChangedEventArgs args)
    {
        if (!IsLoading)
        {
            UpdateSummary();
            UpdateCommands();
        }
    }

    private void UpdateSummary() => GraphSummary =
        $"Selected {Graph.SelectedNodes.Count:N0} / {Graph.Nodes.Count:N0}   Connections {Graph.SelectedConnections.Count:N0} / {Graph.Connections.Count:N0}";

    private void UpdateCommands()
    {
        CommentSelectionCommand.NotifyCanExecuteChanged();
        DeleteSelectionCommand.NotifyCanExecuteChanged();
    }
}

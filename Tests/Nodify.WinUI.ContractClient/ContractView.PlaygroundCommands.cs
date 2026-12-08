using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using GridPath = Microsoft.UI.Xaml.Shapes.Path;
using Nodify;
using Nodify.Interactivity;
using Nodify.Playground;
using Nodify.Playground.WinUI;
using Windows.Foundation;
using GraphContainer = Nodify.ItemContainer;
using PlaygroundNode = Nodify.Playground.NodeViewModel;

namespace ContractClient;

public sealed partial class ContractView
{
    private static async Task VerifyPlaygroundCommandsAsync(Window window, PlaygroundWorkspace workspace, bool nativeInput)
    {
        var model = workspace.Model;
        var editor = workspace.GraphEditor;
        var graph = model.Graph;
        var settings = model.EditorSettings;
        var map = FindVisual<Minimap>(workspace, element => element.Name == "Map");
        var grid = FindVisual<Canvas>(workspace, element => element.Name == "GridLayer");
        await VerifyInitialGridRenderingAsync(grid);
        var toggle = FindVisual<AppBarButton>(workspace, button => button.Label == "Connect nodes");
        var minNodes = FindVisual<NumberBox>(workspace, box => Equals(box.Header, "Min nodes"));
        var maxNodes = FindVisual<NumberBox>(workspace, box => Equals(box.Header, "Max nodes"));
        var noDrop = FindVisual<CheckBox>(workspace, box => Equals(box.Content, "Disable drop connection on node"));
        var showGrid = FindVisual<CheckBox>(workspace, box => Equals(box.Content, "Show grid lines"));

        Require(FindVisual<AppBarButton>(workspace, button => button.Label == "Generate nodes").Command == model.GenerateCommand &&
            FindVisual<AppBarButton>(workspace, button => button.Label == "Performance test").Command == model.PerformanceCommand &&
            FindVisual<AppBarButton>(workspace, button => button.Label == "Reset playground").Command == model.ResetCommand &&
            toggle.Command == model.ToggleConnectionsCommand, "The primary buttons must use the Playground commands.");
        CheckPlaygroundResult("defaults", graph.Nodes.Count == 0 && minNodes.Value == 10 && maxNodes.Value == 100 &&
            model.MinConnectors == 0 && model.MaxConnectors == 4 && model.PerformanceTestNodes == 1000 &&
            model.AsyncLoading && model.ConnectGeneratedNodes && model.CustomPorts && model.ShowGridLines &&
            map.Visibility == Visibility.Visible && !map.ResizeToViewport && !map.IsReadOnly &&
            map.MaxViewportOffset == new Size(2000, 2000) && settings.EnableRealtimeSelection && settings.SelectableNodes &&
            settings.DraggableNodes && settings.CanSelectMultipleNodes && settings.EnablePendingConnectionSnapping &&
            settings.EnablePendingConnectionPreview && !settings.AllowConnectingToConnectorsOnly &&
            !editor.DisablePanning && !editor.DisableZooming && !editor.DisableAutoPanning &&
            editor.GridCellSize == 15 && editor.MinViewportZoom == 0.1 && editor.MaxViewportZoom == 2);

        model.AsyncLoading = false;
        model.ConnectGeneratedNodes = false;
        model.CustomPorts = false;
        minNodes.Value = 13;
        maxNodes.Value = 13;
        model.MinConnectors = model.MaxConnectors = 1;
        settings.GridSpacing = 20;
        settings.LocationX = -120;
        settings.LocationY = 60;
        settings.Zoom = 0.75;
        await model.GenerateCommand.ExecuteAsync(null);
        CheckPlaygroundResult("generate", ReferenceEquals(graph, model.Graph) && graph.Nodes.Count == 12 &&
            graph.Nodes.OfType<VerticalNodeViewModel>().Count() == 6 &&
            graph.Nodes.Cast<FlowNodeViewModel>().All(node => node.Input.Count == 1 && node.Output.Count == 1 &&
                node.Input[0].Shape == ConnectorShape.Circle && node.Output[0].Shape == ConnectorShape.Circle &&
                node.Location.X % 20 == 0 && node.Location.Y % 20 == 0) && graph.Connections.Count == 0);
        CheckPlaygroundResult("generate.viewport", editor.ViewportLocation == new Point(-120, 60) &&
            editor.ViewportZoom == 0.75 && editor.GridCellSize == 20);
        var fineGrid = FindVisual<GridPath>(grid, path => path.Name == "FineGrid");
        Require(fineGrid.Data is GeometryGroup { Children.Count: > 1 } gridGeometry &&
            fineGrid.RenderTransform is CompositeTransform { ScaleX: 15, ScaleY: 15, TranslateX: 0, TranslateY: 0 } &&
            gridGeometry.Children[1] is LineGeometry { StartPoint.X: 1 },
            "The fine grid must use 20 graph units at 75% zoom.");

        var nodes = graph.Nodes.ToArray();
        model.ConnectGeneratedNodes = true;
        for (int attempt = 0; attempt < 4 && graph.Connections.Count == 0; attempt++)
            await model.ToggleConnectionsCommand.ExecuteAsync(null);
        var edges = graph.Connections.ToArray();
        CheckPlaygroundResult("connect", toggle.Label == "Connect nodes" && edges.Length > 0 && nodes.SequenceEqual(graph.Nodes) &&
            edges.All(edge => edge.Input.Connections.Contains(edge) && edge.Output.Connections.Contains(edge)));
        model.ConnectGeneratedNodes = false;
        await model.ToggleConnectionsCommand.ExecuteAsync(null);
        CheckPlaygroundResult("disconnect", toggle.Label == "Disconnect nodes" && graph.Connections.Count == 0 &&
            nodes.SequenceEqual(graph.Nodes) && edges.All(edge => edge.Input.Connections.Count == 0 && edge.Output.Connections.Count == 0));

        model.AsyncLoading = true;
        int uiThread = Environment.CurrentManagedThreadId;
        bool publishedOnUi = true;
        bool publishedInBatches = false;
        void ObservePublish(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs args) =>
            publishedOnUi &= Environment.CurrentManagedThreadId == uiThread;
        void ObserveSummary(object? sender, System.ComponentModel.PropertyChangedEventArgs args)
        {
            if (args.PropertyName == nameof(model.GraphSummary) && graph.Nodes.Count is > 0 and < 1000)
                publishedInBatches = true;
        }
        graph.Nodes.CollectionChanged += ObservePublish;
        model.PropertyChanged += ObserveSummary;
        try
        {
            await model.PerformanceCommand.ExecuteAsync(null);
        }
        finally
        {
            graph.Nodes.CollectionChanged -= ObservePublish;
            model.PropertyChanged -= ObserveSummary;
        }
        CheckPlaygroundResult("performance", graph.Nodes.Count == 1000 && graph.Nodes.All(node => node.GetType() == typeof(FlowNodeViewModel)) &&
            graph.Nodes[1].Location == new Point(500, 0) && graph.Nodes[32].Location == new Point(0, 500) &&
            publishedOnUi && publishedInBatches);
        CheckPlaygroundResult("performance.viewport", editor.ViewportLocation == new Point(-120, 60) && editor.ViewportZoom == 0.75);

        model.ResetCommand.Execute(null);
        CheckPlaygroundResult("reset", graph.Nodes.Count == 0 && graph.Connections.Count == 0 &&
            editor.ViewportLocation == default && editor.ViewportZoom == 1 && graph.SelectedNodes.Count == 0);
        settings.DisablePanning = settings.DisableZooming = settings.DisableAutoPanning = true;
        settings.ResizeToViewport = settings.DisableMinimapControls = true;
        settings.MinimapOffsetX = 120;
        settings.MinimapOffsetY = 150;
        showGrid.IsChecked = false;
        Require(editor.DisablePanning && editor.DisableZooming && editor.DisableAutoPanning && map.IsReadOnly &&
            map.ResizeToViewport && map.MaxViewportOffset == new Size(120, 150) && grid.Visibility == Visibility.Collapsed,
            "Viewport, grid and minimap switches must apply to the live controls.");
        showGrid.IsChecked = true;
        settings.DisablePanning = settings.DisableZooming = false;
        settings.MinZoom = 0.25;
        settings.MaxZoom = 1.5;
        settings.Zoom = 1.25;
        Require(editor.ViewportZoom == 1.25 && editor.MinViewportZoom == 0.25 && editor.MaxViewportZoom == 1.5,
            "Zoom and its limits must apply to the editor.");
        editor.ViewportLocation = new Point(-48, 28);
        Require(fineGrid.RenderTransform is CompositeTransform { TranslateX: -15, TranslateY: -10 },
            "The grid must track panning in both axes.");
        Require(settings.LocationX == -48 && settings.LocationY == 28 && settings.ViewportText.Contains("Zoom", StringComparison.Ordinal),
            "Viewport changes must update inputs and status.");
        settings.MinZoom = 0.1;
        settings.MaxZoom = 2;
        model.ResetCommand.Execute(null);

        if (nativeInput)
        {
            var togglePane = FindVisual<Microsoft.UI.Xaml.Controls.Primitives.ToggleButton>(workspace, button => button.Name == "SettingsToggle");
            var pane = FindVisual<ScrollViewer>(workspace, scroll => scroll.Name == "SettingsPane");
            double graphWidth = editor.ActualWidth;
            Require(pane.Visibility == Visibility.Visible, "The Playground settings are initially expanded.");
            await NativePointer.ClickButtonAsync(window, NativePointer.ToScreen(window, togglePane,
                new Point(togglePane.ActualWidth / 2, togglePane.ActualHeight / 2)), "Hide settings", () => pane.Visibility == Visibility.Collapsed);
            Require(editor.ActualWidth == graphWidth, "Toggling the settings overlay must preserve the viewport width.");
        }

        var source = new FlowNodeViewModel { Title = "Source", Location = new Point(48, 80) };
        source.Output.Add(new ConnectorViewModel { Title = "Output" });
        var destination = new FlowNodeViewModel { Title = "Target", Location = new Point(290, 100) };
        destination.Input.Add(new ConnectorViewModel { Title = "Input" });
        graph.Nodes.Add(source);
        graph.Nodes.Add(destination);
        await WaitForAsync(() => Port(source, source.Output[0]) is { IsLoaded: true } &&
            Port(destination, destination.Input[0]) is { IsLoaded: true }, "Playground command test ports");
        var sourceContainer = (GraphContainer)editor.ContainerFromItem(source);
        var destinationContainer = (GraphContainer)editor.ContainerFromItem(destination);
        var output = Port(source, source.Output[0])!;
        var input = Port(destination, destination.Input[0])!;
        var pending = FindVisual<PendingConnection>(editor, element => ReferenceEquals(element.DataContext, graph.PendingConnection));
        output.UpdateAnchor();
        input.UpdateAnchor();

        settings.EnableRealtimeSelection = false;
        editor.BeginSelecting(new Point(38, 70), SelectionType.Replace);
        editor.UpdateSelection(new Point(535, 260));
        Require(graph.SelectedNodes.Count == 0, "WinUI deferred selection committed before release.");
        editor.EndSelecting();
        Require(graph.SelectedNodes.Count == 2 && graph.SelectedNodes.Contains(source) &&
            graph.SelectedNodes.Contains(destination) && model.GraphSummary.Contains("Selected 2 / 2", StringComparison.Ordinal),
            $"Deferred selection at {editor.SelectedArea}: {model.GraphSummary}; node bounds {sourceContainer.Bounds}, {destinationContainer.Bounds}.");
        CheckPlaygroundResult("selection", true);
        settings.DraggableNodes = settings.SelectableNodes = settings.CanSelectMultipleNodes = false;
        CheckPlaygroundResult("selection.settings", !editor.EnableRealtimeSelection && !editor.CanSelectMultipleItems &&
            !sourceContainer.IsSelectable && !sourceContainer.IsDraggable);

        var insidePort = new Point(input.Anchor.X + 2, input.Anchor.Y + 1);
        output.BeginConnecting();
        output.UpdatePendingConnection(insidePort);
        var preview = FindVisual<Grid>(pending, element => element.Name == "PART_Preview");
        var card = FindVisual<Border>(preview, element => element.Name == "PendingPreviewCard");
        var line = FindVisual<Connection>(pending, _ => true);
        CheckPlaygroundResult("pending.snap-preview", pending.TargetAnchor == input.Anchor &&
            ReferenceEquals(graph.PendingConnection.PreviewTarget, destination.Input[0]) &&
            preview.Visibility == Visibility.Visible && card.Visibility == Visibility.Visible &&
            Canvas.GetLeft(preview) == input.Anchor.X &&
            line.Target == pending.TargetAnchor);
        output.UpdatePendingConnection(new Point(15, 15));
        Require(card.Visibility == Visibility.Collapsed, "The preview card must hide when the pointer leaves a target.");
        output.CancelConnecting();

        settings.EnablePendingConnectionSnapping = settings.EnablePendingConnectionPreview = false;
        output.BeginConnecting();
        output.UpdatePendingConnection(insidePort);
        CheckPlaygroundResult("pending.free-end", pending.TargetAnchor == insidePort && graph.PendingConnection.PreviewTarget == null &&
            preview.Visibility == Visibility.Collapsed);
        output.CancelConnecting();

        var body = new Point(destination.Location.X + destinationContainer.ActualWidth / 2,
            destination.Location.Y + destinationContainer.ActualHeight / 2);
        noDrop.IsChecked = true;
        await DropAsync(body);
        CheckPlaygroundResult("pending.port-only", graph.Connections.Count == 0);
        noDrop.IsChecked = false;
        await DropAsync(body);
        CheckPlaygroundResult("pending.node-drop", graph.Connections.Count == 1 && ReferenceEquals(graph.Connections[0].Input, destination.Input[0]));
        settings.SelectableConnections = settings.CanSelectMultipleConnections = false;
        await WaitForAsync(() => FindVisualOrNull<ConnectionContainer>(editor, edge => edge.IsLoaded) is { IsSelectable: false },
            "Playground disables selection of connections");
        Require(!editor.CanSelectMultipleConnections, "Multiple connection selection must use the live setting.");

        settings.EnableRealtimeSelection = settings.SelectableNodes = settings.DraggableNodes = settings.CanSelectMultipleNodes = true;
        settings.SelectableConnections = settings.CanSelectMultipleConnections = true;
        settings.EnablePendingConnectionPreview = settings.EnablePendingConnectionSnapping = true;
        settings.GridSpacing = 15;
        settings.ResizeToViewport = settings.DisableMinimapControls = false;
        settings.MinimapOffsetX = settings.MinimapOffsetY = 2000;
        model.ResetCommand.Execute(null);
        model.LoadStarterGraphCommand.Execute(null);

        async Task DropAsync(Point point)
        {
            if (!nativeInput)
            {
                output.BeginConnecting();
                output.UpdatePendingConnection(point);
                output.EndConnecting();
                return;
            }

            var canvas = (FrameworkElement)editor.ItemsPanelRoot;
            var start = NativePointer.ToScreen(window, canvas, output.Anchor);
            var end = NativePointer.ToScreen(window, canvas, point);
            await NativePointer.DragAsync(window, start, end, middleButton: false,
                captured: () => output.PointerCaptures is { Count: > 0 },
                moved: () => pending.IsVisible && Math.Abs(pending.TargetAnchor.X - point.X) < 3,
                settleCursor: true);
        }

        Connector? Port(PlaygroundNode node, ConnectorViewModel port) =>
            editor.ContainerFromItem(node) is GraphContainer container
                ? FindVisualOrNull<Connector>(container, element => ReferenceEquals(element.DataContext, port))
                : null;
    }

    private static void CheckPlaygroundResult(string name, bool condition)
    {
        Require(condition, $"WinUI Playground contract failed: {name}");
        Console.WriteLine($"SCENARIO playground.{name}=true");
    }
}

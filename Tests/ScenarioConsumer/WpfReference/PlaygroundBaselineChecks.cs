using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using Nodify;
using Nodify.Interactivity;
using Nodify.Playground;
using static ScenarioConsumer.ScenarioCases;
using ItemContainer = Nodify.ItemContainer;

namespace ScenarioConsumer.WpfReference;

internal static class PlaygroundBaselineChecks
{
    internal static int Run()
    {
        // Load the actual example's resources and view from the reference checkout.
        var app = new Application();
        foreach (string path in new[]
        {
            "Nodify;component/Themes/Nodify.xaml",
            "Nodify;component/Themes/FocusVisual.xaml",
            "Nodify.Shared;component/Themes/Icons.xaml",
            "Nodify.Shared;component/Themes/Nodify.xaml",
            "Nodify.Playground;component/Themes/Nodify.xaml"
        })
        {
            app.Resources.MergedDictionaries.Add(new ResourceDictionary
            {
                Source = new Uri("pack://application:,,,/" + path)
            });
        }
        var window = new MainWindow { Width = 1000, Height = 680 };
        window.Loaded += async (_, _) =>
        {
            try
            {
                await VerifyAsync(window);
                app.Shutdown(0);
            }
            catch (Exception error)
            {
                Console.Error.WriteLine(error);
                app.Shutdown(1);
            }
        };
        return app.Run(window);
    }

    private static async Task VerifyAsync(MainWindow window)
    {
        var model = (PlaygroundViewModel)window.DataContext;
        var graph = model.GraphViewModel;
        var settings = model.Settings;
        var editor = ((NodifyEditorView)window.FindName("EditorView")).EditorInstance;
        var options = EditorSettings.Instance;
        await LayoutAsync();
        Check("defaults", graph.Nodes.Count == 0 && settings.MinNodes == 10 && settings.MaxNodes == 100 &&
            settings.MinConnectors == 0 && settings.MaxConnectors == 4 && settings.PerformanceTestNodes == 1000 &&
            settings.AsyncLoading && settings.ShouldConnectNodes && settings.UseCustomConnectors &&
            settings.ShowGridLines && settings.ShowMinimap && !settings.ResizeToViewport &&
            !settings.DisableMinimapControls && settings.MinimapMaxViewportOffset.Size == new Size(2000, 2000) &&
            options.EnableRealtimeSelection && options.SelectableNodes && options.DraggableNodes &&
            options.CanSelectMultipleNodes && options.EnablePendingConnectionSnapping && options.EnablePendingConnectionPreview &&
            !options.AllowConnectingToConnectorsOnly && !options.DisablePanning && !options.DisableZooming && !options.DisableAutoPanning &&
            editor.GridCellSize == 15 && editor.MinViewportZoom == 0.1 && editor.MaxViewportZoom == 2);

        settings.AsyncLoading = false;
        settings.ShouldConnectNodes = false;
        settings.UseCustomConnectors = false;
        settings.MinNodes = 13;
        settings.MaxNodes = 13;
        settings.MinConnectors = 1;
        settings.MaxConnectors = 1;
        options.GridSpacing = 20;
        options.Location.Value = new Point(-120, 60);
        options.Zoom = 0.75;
        model.GenerateRandomNodesCommand.Execute(null);
        await LayoutAsync();
        Check("generate", graph.Nodes.Count == 12 && graph.Nodes.OfType<VerticalNodeViewModel>().Count() == 6 &&
            graph.Nodes.Cast<FlowNodeViewModel>().All(node => node.Input.Count == 1 && node.Output.Count == 1 &&
                node.Input[0].Shape == ConnectorShape.Circle && node.Output[0].Shape == ConnectorShape.Circle &&
                node.Location.X % 20 == 0 && node.Location.Y % 20 == 0) && graph.Connections.Count == 0);
        Check("generate.viewport", editor.ViewportLocation == new Point(-120, 60) && editor.ViewportZoom == 0.75);

        var nodes = graph.Nodes.ToArray();
        settings.ShouldConnectNodes = true;
        for (int attempt = 0; attempt < 4 && graph.Connections.Count == 0; attempt++)
            model.ToggleConnectionsCommand.Execute(null);
        var edges = graph.Connections.ToArray();
        Check("connect", model.ConnectNodesText == "CONNECT NODES" && edges.Length > 0 &&
            nodes.SequenceEqual(graph.Nodes) && edges.All(edge => edge.Input.Connections.Contains(edge) && edge.Output.Connections.Contains(edge)));
        settings.ShouldConnectNodes = false;
        model.ToggleConnectionsCommand.Execute(null);
        Check("disconnect", model.ConnectNodesText == "DISCONNECT NODES" && graph.Connections.Count == 0 &&
            nodes.SequenceEqual(graph.Nodes) && edges.All(edge => edge.Input.Connections.Count == 0 && edge.Output.Connections.Count == 0));

        settings.AsyncLoading = true;
        model.PerformanceTestCommand.Execute(null);
        var timeout = System.Diagnostics.Stopwatch.StartNew();
        while (graph.Nodes.Count != 1000 && timeout.Elapsed < TimeSpan.FromSeconds(10))
            await Task.Delay(20);
        await LayoutAsync();
        Check("performance", graph.Nodes.Count == 1000 && graph.Nodes.All(node => node.GetType() == typeof(FlowNodeViewModel)) &&
            graph.Nodes[1].Location == new Point(500, 0) && graph.Nodes[32].Location == new Point(0, 500));
        Check("performance.viewport", editor.ViewportLocation == new Point(-120, 60) && editor.ViewportZoom == 0.75);

        model.ResetCommand.Execute(null);
        await LayoutAsync();
        Check("reset", graph.Nodes.Count == 0 && graph.Connections.Count == 0 &&
            editor.ViewportLocation == default && editor.ViewportZoom == 1);

        var source = new FlowNodeViewModel { Title = "Source", Location = new Point(400, 150) };
        source.Output.Add(new ConnectorViewModel { Title = "Output" });
        var destination = new FlowNodeViewModel { Title = "Target", Location = new Point(640, 160) };
        destination.Input.Add(new ConnectorViewModel { Title = "Input" });
        graph.Nodes.Add(source);
        graph.Nodes.Add(destination);
        await LayoutAsync();
        var sourceContainer = (ItemContainer)editor.ItemContainerGenerator.ContainerFromItem(source);
        var destinationContainer = (ItemContainer)editor.ItemContainerGenerator.ContainerFromItem(destination);
        var output = Find<Connector>(sourceContainer, element => ReferenceEquals(element.DataContext, source.Output[0]));
        var input = Find<Connector>(destinationContainer, element => ReferenceEquals(element.DataContext, destination.Input[0]));
        var pending = Find<PendingConnection>(editor, element => ReferenceEquals(element.DataContext, graph.PendingConnection));
        output.UpdateAnchor();
        input.UpdateAnchor();

        options.EnableRealtimeSelection = false;
        var start = new Point(390, 140);
        editor.BeginSelecting(start, SelectionType.Replace);
        editor.UpdateSelection(new Vector(460, 200));
        Require(graph.SelectedNodes.Count == 0, "WPF deferred selection committed before release.");
        editor.EndSelecting();
        Check("selection", graph.SelectedNodes.SequenceEqual(new NodeViewModel[] { source, destination }));
        options.DraggableNodes = false;
        options.SelectableNodes = false;
        options.CanSelectMultipleNodes = false;
        Check("selection.settings", !editor.EnableRealtimeSelection && !editor.CanSelectMultipleItems &&
            !sourceContainer.IsSelectable && !sourceContainer.IsDraggable);

        var insidePort = new Point(input.Anchor.X + 2, input.Anchor.Y + 1);
        output.BeginConnecting();
        output.UpdatePendingConnection(insidePort);
        Check("pending.snap-preview", pending.TargetAnchor == input.Anchor && ReferenceEquals(graph.PendingConnection.PreviewTarget, destination.Input[0]));
        output.CancelConnecting();

        options.EnablePendingConnectionSnapping = false;
        options.EnablePendingConnectionPreview = false;
        output.BeginConnecting();
        output.UpdatePendingConnection(insidePort);
        Check("pending.free-end", pending.TargetAnchor == insidePort && graph.PendingConnection.PreviewTarget == null);
        output.CancelConnecting();

        var body = new Point(destination.Location.X + destinationContainer.ActualWidth / 2,
            destination.Location.Y + destinationContainer.ActualHeight / 2);
        options.AllowConnectingToConnectorsOnly = true;
        output.BeginConnecting();
        output.UpdatePendingConnection(body);
        output.EndConnecting();
        Check("pending.port-only", graph.Connections.Count == 0);
        options.AllowConnectingToConnectorsOnly = false;
        output.BeginConnecting();
        output.UpdatePendingConnection(body);
        output.EndConnecting();
        Check("pending.node-drop", graph.Connections.Count == 1 &&
            ReferenceEquals(graph.Connections[0].Input, destination.Input[0]));

        static async Task LayoutAsync() => await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
    }

    private static void Check(string name, bool condition)
    {
        Require(condition, $"WPF Playground contract failed: {name}");
        Record($"playground.{name}", condition);
    }

    private static T Find<T>(DependencyObject root, Predicate<T> match) where T : DependencyObject
    {
        var pending = new Stack<DependencyObject>();
        pending.Push(root);
        while (pending.TryPop(out var element))
        {
            if (element is T typed && match(typed))
                return typed;
            for (int index = 0; index < VisualTreeHelper.GetChildrenCount(element); index++)
                pending.Push(VisualTreeHelper.GetChild(element, index));
        }
        throw new InvalidOperationException($"WPF Playground element not found: {typeof(T).Name}");
    }
}

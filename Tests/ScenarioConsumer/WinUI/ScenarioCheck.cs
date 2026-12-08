using System.Collections.ObjectModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Nodify;
using Windows.Foundation;
using ItemContainer = Nodify.ItemContainer;
using static ScenarioConsumer.ScenarioCases;

namespace ScenarioConsumer.WinUI;

internal static class ScenarioCheck
{
    internal static async Task RunAsync(ScenarioView root, ObservableCollection<ScenarioCard> cards,
        ObservableCollection<ScenarioConnection> edges)
    {
        var editor = root.Editor;
        await Ready(() => editor.ActualWidth > 420 && editor.ItemsExtent.Width > 10000 &&
            editor.ContainerFromItem(cards[94]) is ItemContainer, "The 95-card graph did not load");
        ViewportChecks.VerifyZoomLimits(editor, new ScenarioNodifyEditor());
        ViewportChecks.VerifyFitToScreen(editor);

        editor.ViewportZoom = 0.19;
        editor.ViewportLocation = default;
        await Ready(() => !editor.UpdatePending, "Initial viewport update");
        Overview("overview.95", 94, false);
        cards.Add(App.NewCard(95));
        await Ready(() => editor.ContainerFromItem(cards[95]) is ItemContainer && !editor.UpdatePending,
            "The threshold card did not load");
        Overview("overview.96.existing", 0, true);
        Overview("overview.96.new", 95, true);
        cards.Add(App.NewCard(96));
        await Ready(() => editor.ContainerFromItem(cards[96]) is ItemContainer && !editor.UpdatePending,
            "The new card above the threshold did not load");
        Overview("overview.97.new", 96, true);

        editor.ViewportZoom = 0.2;
        await Ready(() => !editor.UpdatePending, "Update the detail area at exactly 20%");
        Overview("overview.20.near", 0, false);
        Overview("overview.20.far", 96, true);
        Card(96).Location = new Point(80, 100);
        Record("location.two-way", cards[96].Location == new Point(80, 100));
        Overview("overview.move.near", 96, false);
        var (farX, farY) = CardPosition(96);
        cards[96].Location = new Point(farX, farY);
        Record("location.model-to-view", Card(96).Location == new Point(farX, farY));
        Overview("overview.move.far", 96, true);
        editor.BringIntoView(new Point(farX + CardWidth / 2, farY + CardHeight / 2), animated: false);
        await Ready(() => !editor.UpdatePending, "Pan to the far card");
        Overview("overview.pan.near", 96, false);
        Overview("overview.pan.far", 0, true);
        cards.RemoveAt(96);
        cards.RemoveAt(95);
        await Ready(() => editor.Items.Count == 95 && !editor.UpdatePending, "Return below the overview threshold");
        Overview("overview.back-to-95", 94, false);

        editor.ViewportLocation = default;
        editor.ViewportZoom = 1;
        Record("fit.no-selection", editor.FitSelectionCommand.CanExecute(null));
        editor.Select(Card(0));
        Record("fit.selected", editor.FitSelectionCommand.CanExecute(null));
        bool deferred = false;
        bool captured = false;
        editor.DeferredFitRequested += () => deferred = true;
        editor.ViewCaptured += () => captured = true;
        editor.FitAfterAnimation = true;
        editor.DisablePanning = true;
        Record("fit.panning-disabled", editor.FitSelectionCommand.CanExecute(null));
        editor.DisablePanning = false;
        editor.FitSelectionCommand.Execute(null);
        Record("fit.deferred-notified", deferred && !editor.FitAfterAnimation);
        Record("fit.view-captured", captured);
        Record("fit.center", editor.ViewportLocation.X + editor.ViewportSize.Width / 2,
            editor.ViewportLocation.Y + editor.ViewportSize.Height / 2);
        Require(deferred && captured, "The fit callbacks did not run");

        editor.ViewportZoom = 1;
        editor.ViewportLocation = default;
        editor.ActivateNavigationLayer(Nodify.Interactivity.KeyboardNavigationLayerId.Nodes);
        editor.Select(Card(0));
        Require(editor.Focus(FocusState.Programmatic), "Could not focus the editor");
        bool navigated = editor.NavigateFromSelection(FocusNavigationDirection.Right);
        Record("focus.right", navigated && editor.SelectedCard == cards[1] &&
            ReferenceEquals(FocusManager.GetFocusedElement(editor.XamlRoot), Card(1)));
        Require(navigated && editor.SelectedCard == cards[1], "Moving focus right did not select the next card");

        foreach (var item in Curves)
        {
            var connection = App.CreateConnection(item, root.CreateConnection());
            var figure = connection.ConnectionGeometry.Figures[0];
            var cubic = figure.Segments.OfType<BezierSegment>().Single();
            Record($"curve.{item.Name}.controls", cubic.Point1.X, cubic.Point1.Y, cubic.Point2.X, cubic.Point2.Y);

            var figures = connection.ConnectionGeometry.Figures;
            Require(figures.Count == 2, $"Expected a curve and an end arrow for {item.Name}");
            var arrow = figures[1];
            Point[] vertices = arrow.Segments.SelectMany(segment => segment switch
            {
                LineSegment line => new[] { line.Point },
                PolyLineSegment lines => lines.Points.AsEnumerable(),
                _ => Array.Empty<Point>()
            }).ToArray();
            Require(arrow.IsClosed && arrow.IsFilled && vertices.Length == 2, $"Expected a triangle for {item.Name}");
            Record($"curve.{item.Name}.arrow", arrow.StartPoint.X, arrow.StartPoint.Y,
                vertices[0].X, vertices[0].Y, vertices[1].X, vertices[1].Y);
            edges.Clear();
            edges.Add(connection);
            await Ready(() => connection.IsLoaded && Find<Border>(connection, "PART_Label") is { ActualWidth: > 0 },
                $"Draw the label of {item.Name}");
            var label = Find<Border>(connection, "PART_Label")!;
            Record($"curve.{item.Name}.label", Canvas.GetLeft(label) + label.ActualWidth / 2,
                Canvas.GetTop(label) + label.ActualHeight / 2);
        }

        var edge = App.CreateConnection(Curves[0], root.CreateConnection());
        edges.Clear();
        edges.Add(edge);
        await Ready(() => edge.IsLoaded, "Prepare the custom cutting visual");
        var removed = new List<object?>();
        editor.RemoveConnectionCommand = new CommunityToolkit.Mvvm.Input.RelayCommand<object>(value =>
        {
            removed.Add(value);
            if (Equals(value, Link))
                edges.Remove(edge);
        });
        NodifyEditor.EnableCuttingLinePreview = true;
        editor.BeginCutting(new Point(56, 50));
        editor.UpdateCuttingLine(new Point(69, 50));
        Record("cut.chord-misses", !CuttingLine.GetIsOverElement(edge));
        editor.EndCutting();
        Require(removed.Count == 0, "Cutting the chord unexpectedly removed the curved edge");
        editor.BeginCutting(new Point(72, 65));
        editor.UpdateCuttingLine(new Point(78, 65));
        Record("cut.curve-preview", CuttingLine.GetIsOverElement(edge));
        root.Cutting.IsChecked = false;
        await Ready(() => !editor.IsCuttingEnabled, "Update the cutting option through the XAML binding");
        Record("cut.disable-cancels", !editor.IsCutting && removed.Count == 0 && !CuttingLine.GetIsOverElement(edge));
        Record("cut.gesture-unbound", editor.ActualGestures.Editor.Cutting.Value is null);
        editor.IsCuttingEnabled = true;
        Record("cut.gesture-restored", editor.ActualGestures.Editor.Cutting.Value is not null);
        await Ready(() => root.Cutting.IsChecked == true, "Update the bound toggle from the editor");
        editor.BeginCutting(new Point(72, 65));
        editor.UpdateCuttingLine(new Point(78, 65));
        editor.EndCutting();
        editor.EndCutting();
        Record("cut.once", removed.SequenceEqual(new object[] { Link }));
        Require(removed.SequenceEqual(new object[] { Link }), "The curve was not removed exactly once");
        await Ready(() => !edge.IsLoaded, "Remove the cut connection from the visual tree");
        Record("cut.removed", edges.Count == 0 && !edge.IsLoaded);

        ItemContainer Card(int index) => (ItemContainer)editor.ContainerFromItem(cards[index]);

        void Overview(string name, int index, bool expected)
        {
            bool actual = ScenarioNodifyEditor.GetIsOverviewCard(Card(index));
            Record(name, actual);
            Require(actual == expected, $"Unexpected overview state for {name}");
        }
    }

    internal static async Task Ready(Func<bool> ready, string action)
    {
        var timeout = DateTime.UtcNow.AddSeconds(5);
        while (!ready())
        {
            if (DateTime.UtcNow >= timeout)
                throw new TimeoutException(action);
            await Task.Delay(20);
        }
    }

    internal static T? Find<T>(DependencyObject root, string name) where T : FrameworkElement
    {
        if (root is T element && element.Name == name)
            return element;
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            if (Find<T>(VisualTreeHelper.GetChild(root, i), name) is { } child)
                return child;
        }
        return null;
    }
}

using System.Collections.ObjectModel;
using System.Globalization;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.Input;
using Nodify;
using static ScenarioConsumer.ScenarioCases;

namespace ScenarioConsumer.WpfReference;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        // Isolate scripted viewport movement from automatic focus when the window opens.
        NodifyEditor.AutoFocusFirstElement = false;
        NodifyEditor.AutoPanOnNodeFocus = false;
        if (args.Contains("--verify-calculator-gif"))
            return CalculatorGifWpf.Run();
        if (args.Contains("--verify-playground"))
            return PlaygroundBaselineChecks.Run();
        if (args.Contains("--verify-right-click"))
            return RunRightClick();
        var cards = new ObservableCollection<GraphNode>(Enumerable.Range(0, 95).Select(NewCard));
        var style = new Style(typeof(ItemContainer));
        style.Setters.Add(new Setter(FrameworkElement.WidthProperty, CardWidth));
        style.Setters.Add(new Setter(FrameworkElement.HeightProperty, CardHeight));
        style.Setters.Add(new Setter(ItemContainer.LocationProperty, new Binding(nameof(GraphNode.Location))
        {
            Mode = BindingMode.TwoWay
        }));
        var editor = new ScenarioNodifyEditor
        {
            ItemsSource = cards,
            ItemContainerStyle = style
        };
        // The fixtures provide explicit connection controls instead of the default connection template.
        editor.SetValue(NodifyEditor.ConnectionTemplateProperty, null);
        var window = new Window { Title = "Nodify WPF — Scenario reference", Width = 740, Height = 410, Content = editor };
        var app = new Application();
        window.Loaded += async (_, _) =>
        {
            try
            {
                await RunAsync(editor, cards);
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

    private static int RunRightClick()
    {
        var editor = RightClickChecks.CreateEditor();
        var window = new Window { Title = "Nodify WPF right-click contract", Width = 480, Height = 320, Content = editor };
        var app = new Application();
        window.Loaded += async (_, _) =>
        {
            try
            {
                await RightClickChecks.VerifyAsync(window, editor);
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

    private static async Task RunAsync(ScenarioNodifyEditor editor, ObservableCollection<GraphNode> cards)
    {
        await Layout();
        editor.MinViewportZoom = ScenarioMinimumZoom;
        ViewportChecks.VerifyZoomLimits(editor, new ScenarioNodifyEditor());
        ViewportChecks.VerifyFitToScreen(editor);

        editor.ViewportZoom = 0.19;
        editor.ViewportLocation = default;
        await Layout();
        Overview("overview.95", 94, false);
        cards.Add(NewCard(95));
        await Layout();
        Overview("overview.96.existing", 0, true);
        Overview("overview.96.new", 95, true);
        cards.Add(NewCard(96));
        await Layout();
        Overview("overview.97.new", 96, true);

        editor.ViewportZoom = 0.2;
        await Layout();
        Overview("overview.20.near", 0, false);
        Overview("overview.20.far", 96, true);
        Card(96).SetCurrentValue(ItemContainer.LocationProperty, new Point(80, 100));
        Record("location.two-way", cards[96].Location == new Point(80, 100));
        Overview("overview.move.near", 96, false);
        var (farX, farY) = CardPosition(96);
        cards[96].Location = new Point(farX, farY);
        Record("location.model-to-view", Card(96).Location == new Point(farX, farY));
        Overview("overview.move.far", 96, true);
        editor.BringIntoView(new Point(farX + CardWidth / 2, farY + CardHeight / 2), animated: false);
        await Layout();
        Overview("overview.pan.near", 96, false);
        Overview("overview.pan.far", 0, true);
        cards.RemoveAt(96);
        cards.RemoveAt(95);
        await Layout();
        Overview("overview.back-to-95", 94, false);

        editor.ViewportLocation = default;
        editor.ViewportZoom = 1;
        Record("fit.no-selection", editor.FitSelectionCommand.CanExecute(null));
        editor.SelectedItem = cards[0];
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

        editor.ViewportZoom = 1;
        editor.ViewportLocation = default;
        editor.SelectedItem = cards[0];
        await Layout();
        Require(editor.Focus(), "Could not focus the WPF editor");
        editor.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(editor),
            Environment.TickCount, Key.Right) { RoutedEvent = Keyboard.KeyDownEvent });
        bool focused = ReferenceEquals(editor.SelectedItem, cards[1]) && ReferenceEquals(Keyboard.FocusedElement, Card(1));
        Record("focus.right", focused);
        Require(focused, "The original WPF editor did not focus and select the next card");

        foreach (var item in Curves)
        {
            var connection = CreateConnection(item);
            editor.Connections = new FrameworkElement[] { connection };
            await Layout();
            var geometry = PathGeometry.CreateFromGeometry(connection.RenderedGeometry);
            Require(geometry.Figures.Count > 0, $"No WPF rendered curve for {item.Name}. Loaded: {connection.IsLoaded}. Size: {connection.RenderSize}. Parent: {VisualTreeHelper.GetParent(connection)}.");
            var figure = geometry.Figures[0];
            Point[] controls = figure.Segments.SelectMany(segment => segment switch
            {
                BezierSegment curve => new[] { curve.Point1, curve.Point2 },
                PolyBezierSegment curves => curves.Points.Take(2).ToArray(),
                _ => Array.Empty<Point>()
            }).ToArray();
            Require(controls.Length == 2, $"Expected a cubic for {item.Name}");
            Record($"curve.{item.Name}.controls", controls[0].X, controls[0].Y, controls[1].X, controls[1].Y);

            Require(geometry.Figures.Count == 2, $"Expected a curve and an end arrow for {item.Name}");
            var arrow = geometry.Figures[1];
            Point[] vertices = arrow.Segments.SelectMany(segment => segment switch
            {
                LineSegment line => new[] { line.Point },
                PolyLineSegment lines => lines.Points.AsEnumerable(),
                _ => Array.Empty<Point>()
            }).ToArray();
            Require(arrow.IsClosed && arrow.IsFilled && vertices.Length == 2, $"Expected a triangle for {item.Name}");
            Record($"curve.{item.Name}.arrow", arrow.StartPoint.X, arrow.StartPoint.Y,
                vertices[0].X, vertices[0].Y, vertices[1].X, vertices[1].Y);

            var textPosition = typeof(ScenarioConnection).GetMethod("GetTextPosition",
                BindingFlags.Instance | BindingFlags.NonPublic)!;
            var text = new FormattedText("Route", CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                new Typeface("Segoe UI"), 12, Brushes.Black, 1);
            var position = (Point)textPosition.Invoke(connection, [text, connection.Source, connection.Target])!;
            Record($"curve.{item.Name}.label", position.X + text.Width / 2, position.Y + text.Height / 2);
        }

        var edge = CreateConnection(Curves[0]);
        var edges = new ObservableCollection<ScenarioConnection> { edge };
        editor.Connections = edges;
        await Layout();
        var removed = new List<object?>();
        editor.RemoveConnectionCommand = new RelayCommand<object>(value =>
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
        editor.IsCuttingEnabled = false;
        Record("cut.disable-cancels", !editor.IsCutting && removed.Count == 0 && !CuttingLine.GetIsOverElement(edge));
        Record("cut.gesture-unbound", ReferenceEquals(editor.ActualGestures.Editor.Cutting.Value, Nodify.Interactivity.MultiGesture.None));
        editor.IsCuttingEnabled = true;
        Record("cut.gesture-restored", !ReferenceEquals(editor.ActualGestures.Editor.Cutting.Value, Nodify.Interactivity.MultiGesture.None));
        editor.BeginCutting(new Point(72, 65));
        editor.UpdateCuttingLine(new Point(78, 65));
        editor.EndCutting();
        editor.EndCutting();
        Record("cut.once", removed.SequenceEqual(new object[] { Link }));
        Require(removed.SequenceEqual(new object[] { Link }), "The original curve was not removed exactly once");
        await Layout();
        Record("cut.removed", edges.Count == 0 && PresentationSource.FromVisual(edge) is null);

        ItemContainer Card(int index) =>
            (ItemContainer)editor.ItemContainerGenerator.ContainerFromItem(cards[index]);

        void Overview(string name, int index, bool expected)
        {
            bool actual = ScenarioNodifyEditor.GetIsOverviewCard(Card(index));
            Record(name, actual);
            Require(actual == expected, $"Unexpected overview state for {name}");
        }

        async Task Layout()
        {
            editor.UpdateLayout();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            editor.UpdateLayout();
        }
    }

    private static GraphNode NewCard(int index)
    {
        var (x, y) = CardPosition(index);
        return new GraphNode(new Point(x, y));
    }

    private static ScenarioConnection CreateConnection(CurveCase item) => new()
    {
        Source = new Point(item.SourceX, item.SourceY),
        Target = new Point(item.TargetX, item.TargetY),
        SourceOrientation = item.VerticalSource ? Orientation.Vertical : Orientation.Horizontal,
        TargetOrientation = item.VerticalTarget ? Orientation.Vertical : Orientation.Horizontal,
        Direction = item.Backward ? ConnectionDirection.Backward : ConnectionDirection.Forward,
        SourceOffsetMode = ConnectionOffsetMode.None,
        TargetOffsetMode = ConnectionOffsetMode.None,
        Spacing = 0,
        ArrowEnds = ArrowHeadEnds.End,
        ArrowSize = new Size(8, 8),
        Fill = Brushes.DodgerBlue,
        Stroke = Brushes.DodgerBlue,
        StrokeThickness = 2,
        Text = "Route",
        DataContext = Link
    };
}

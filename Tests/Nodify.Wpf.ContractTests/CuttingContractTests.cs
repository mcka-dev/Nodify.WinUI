using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using Xunit;
using Path = System.Windows.Shapes.Path;

namespace Nodify.Wpf.ContractTests;

public sealed class CuttingContractTests
{
    [Fact]
    public Task CuttingUsesExactTypeAndVisualPathAndKeepsPreviewAndCommandsInOrder() => StaThread.Run(() =>
    {
        var firstModel = new object();
        var secondModel = new object();
        var derivedModel = new object();
        var customModel = new object();
        var editorModel = new object();
        var first = Horizontal(new Connection(), 35, firstModel);
        var second = Horizontal(new LineConnection(), 65, secondModel);
        var derived = Horizontal(new DerivedCutConnection(), 90, derivedModel);
        // This curve reaches y=62.5 at its midpoint, inside a bounding box extending to y=10.
        var figure = new PathFigure { StartPoint = new Point(10, 10), IsFilled = false };
        figure.Segments.Add(new BezierSegment(new Point(10, 80), new Point(130, 80), new Point(130, 10), true));
        var customPath = new Path
        {
            DataContext = customModel,
            Data = new PathGeometry { Figures = { figure } },
            Stroke = Brushes.Red,
            StrokeThickness = 2,
            Stretch = Stretch.None
        };
        var editor = new NodifyEditor
        {
            Connections = new FrameworkElement[] { first, second, derived, customPath },
            ConnectionTemplate = null!,
            DataContext = editorModel,
            DisableAutoPanning = true
        };
        using var source = new HwndSource(new HwndSourceParameters("Nodify cutting contract")
        {
            Width = 300, Height = 160, WindowStyle = 0
        });
        source.RootVisual = editor;
        editor.Dispatcher.Invoke(() => { }, DispatcherPriority.Loaded);
        editor.UpdateLayout();
        Assert.True(first.IsMeasureValid && customPath.IsMeasureValid,
            $"Connection visuals did not measure; first parent {VisualTreeHelper.GetParent(first)}, path parent {VisualTreeHelper.GetParent(customPath)}.");

        var trace = new List<string>();
        editor.CuttingStartedCommand = new RecordingCommand(value =>
            ReferenceEquals(value, editorModel) && editor.IsCutting, _ => trace.Add("start"));
        editor.CuttingCompletedCommand = new RecordingCommand(value =>
            ReferenceEquals(value, editorModel) && !editor.IsCutting, _ => trace.Add("complete"));
        var removed = new List<object?>();
        editor.RemoveConnectionCommand = new RecordingCommand(_ => true, value => removed.Add(value));
        bool preview = NodifyEditor.EnableCuttingLinePreview;
        bool cancel = NodifyEditor.AllowCuttingCancellation;
        bool registeredPath = NodifyEditor.CuttingConnectionTypes.Add(typeof(Path));
        try
        {
            NodifyEditor.EnableCuttingLinePreview = true;
            NodifyEditor.AllowCuttingCancellation = true;
            editor.BeginCutting(new Point(70, 18));
            editor.BeginCutting(new Point(150, 140));
            editor.UpdateCuttingLine(new Point(70, 25));
            Assert.False(CuttingLine.GetIsOverElement(customPath));
            editor.UpdateCuttingLine(new Vector(0, 84));
            Assert.Equal(new Point(70, 109), editor.CuttingLineEnd);
            Assert.True(CuttingLine.GetIsOverElement(first), $"Cubic was not hit: Ink bounds {first.RenderedGeometry.Bounds}, type registered {NodifyEditor.CuttingConnectionTypes.Contains(first.GetType())}.");
            Assert.True(CuttingLine.GetIsOverElement(second), $"Line was not hit: Ink bounds {second.RenderedGeometry.Bounds}, type registered {NodifyEditor.CuttingConnectionTypes.Contains(second.GetType())}.");
            Assert.True(CuttingLine.GetIsOverElement(customPath), $"Custom path was not hit: Ink bounds {customPath.RenderedGeometry.Bounds}, type registered {NodifyEditor.CuttingConnectionTypes.Contains(customPath.GetType())}.");
            Assert.False(CuttingLine.GetIsOverElement(derived));
            editor.CancelCutting();
            Assert.Empty(removed);
            Assert.False(CuttingLine.GetIsOverElement(first));
            Assert.False(CuttingLine.GetIsOverElement(customPath));
            Assert.Equal(new[] { "start", "complete" }, trace);

            NodifyEditor.AllowCuttingCancellation = false;
            editor.BeginCutting(new Point(70, 18));
            editor.UpdateCuttingLine(new Point(70, 109));
            editor.CancelCutting();
            editor.EndCutting();
            Assert.Equal(new[] { customModel, secondModel, firstModel }, removed);
            Assert.Equal(new[] { "start", "complete", "start", "complete" }, trace);
            Assert.False(CuttingLine.GetIsOverElement(second));

            editor.RemoveConnectionCommand = null;
            var localParameters = new List<object?>();
            first.DisconnectCommand = new RecordingCommand(_ => true, value => localParameters.Add(value));
            editor.BeginCutting(new Point(70, 28));
            editor.UpdateCuttingLine(new Point(70, 45));
            editor.EndCutting();
            Assert.Single(localParameters);
            Assert.Null(localParameters[0]);
        }
        finally
        {
            NodifyEditor.EnableCuttingLinePreview = preview;
            NodifyEditor.AllowCuttingCancellation = cancel;
            if (registeredPath)
                NodifyEditor.CuttingConnectionTypes.Remove(typeof(Path));
        }
    });

    private static T Horizontal<T>(T connection, double y, object model) where T : BaseConnection
    {
        connection.Source = new Point(10, y);
        connection.Target = new Point(130, y);
        connection.SourceOffset = connection.TargetOffset = default;
        connection.DataContext = model;
        return connection;
    }
}

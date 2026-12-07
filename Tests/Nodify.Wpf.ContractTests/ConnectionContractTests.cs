using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using Nodify.ContractTests;
using Nodify.Events;
using Xunit;

namespace Nodify.Wpf.ContractTests;

public sealed class ConnectionContractTests
{
    [Fact]
    public Task RenderedGeometryUsesTheDerivedBezier() => StaThread.Run(() =>
    {
        var curve = new CustomCurve
        {
            Source = ContractScenario.CurveStart.ToWpfPoint(),
            Target = ContractScenario.CurveEnd.ToWpfPoint(),
            SourceOffsetMode = ConnectionOffsetMode.None,
            TargetOffsetMode = ConnectionOffsetMode.None,
            ArrowEnds = ArrowHeadEnds.None,
            Stroke = Brushes.Black,
            StrokeThickness = 2,
        };
        curve.Measure(new Size(400, 300));
        curve.Arrange(new Rect(0, 0, 400, 300));
        var pen = new Pen(curve.Stroke, curve.StrokeThickness);
        Assert.True(curve.RenderedGeometry.StrokeContains(pen, ContractScenario.CurveOnStroke.ToWpfPoint()), "Original route must pass through its cubic midpoint.");
        Assert.False(curve.RenderedGeometry.StrokeContains(pen, ContractScenario.CurveOffStroke.ToWpfPoint()));

        curve.Target = new Point(240, 0);
        curve.Measure(new Size(400, 300));
        curve.Arrange(new Rect(0, 0, 400, 300));
        Assert.True(curve.RenderedGeometry.StrokeContains(pen, new Point(120, 60)), "Changed target must move the rendered midpoint.");
        Assert.False(curve.RenderedGeometry.StrokeContains(pen, new Point(60, 60)));
    });

    [Theory]
    [InlineData(false, true)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public Task SplitRaisesTheModelAndGraphPointBeforeConsultingTheCommand(bool handled, bool allowed)
        => StaThread.Run(() =>
    {
        var model = new object();
        var curve = new CustomCurve { DataContext = model };
        var parent = new Border { Child = curve };
        var point = new Point(60, 60);
        var trace = new List<string>();
        parent.AddHandler(BaseConnection.SplitEvent, new ConnectionEventHandler((sender, args) =>
        {
            Assert.Same(parent, sender);
            Assert.Same(curve, args.OriginalSource);
            Assert.Same(model, args.Connection);
            Assert.Equal(point, args.SplitLocation);
            args.Handled = handled;
            trace.Add("event");
        }));
        curve.SplitCommand = new RecordingCommand(parameter =>
        {
            Assert.Equal(point, Assert.IsType<Point>(parameter));
            trace.Add("can execute");
            return allowed;
        }, parameter =>
        {
            Assert.Equal(point, Assert.IsType<Point>(parameter));
            trace.Add("execute");
        });

        curve.SplitAtLocation(point);
        var expected = new List<string> { "event" };
        if (!handled)
        {
            expected.Add("can execute");
            if (allowed)
                expected.Add("execute");
        }
        Assert.Equal(expected, trace);
    });

    [Theory]
    [InlineData(false, true)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public Task DisconnectRoutesTheModelAndConsultsTheLocalCommandSeparately(bool handled, bool editorCanExecute)
        => StaThread.Run(() =>
    {
        using var source = new HwndSource(new HwndSourceParameters("Nodify disconnect contract")
        {
            Width = 260, Height = 160, WindowStyle = 0
        });
        var editor = new NodifyEditor();
        var model = new object();
        var connection = new CustomCurve { DataContext = model };
        var container = new Border { Child = connection };
        var trace = new List<string>();
        connection.Disconnect += (_, args) =>
        {
            Assert.Same(connection, args.OriginalSource);
            Assert.Same(model, args.Connection);
            args.Handled = handled;
            trace.Add("local-event");
        };
        editor.RemoveConnectionCommand = new RecordingCommand(parameter =>
        {
            Assert.Same(model, parameter);
            trace.Add("editor-can");
            return editorCanExecute;
        }, _ => trace.Add("editor-execute"));
        connection.DisconnectCommand = new RecordingCommand(parameter =>
        {
            Assert.Null(parameter);
            trace.Add("local-can");
            return true;
        }, parameter =>
        {
            Assert.Null(parameter);
            trace.Add("local-execute");
        });
        editor.Items.Add(container);
        source.RootVisual = editor;
        editor.UpdateLayout();
        connection.Remove();
        var expected = new List<string> { "local-event" };
        if (!handled)
        {
            expected.Add("editor-can");
            if (editorCanExecute)
                expected.Add("editor-execute");
            expected.Add("local-can");
            expected.Add("local-execute");
        }
        Assert.Equal(expected, trace);
    });
}

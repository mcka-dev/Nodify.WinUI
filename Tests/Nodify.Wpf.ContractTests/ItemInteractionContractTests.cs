using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using Nodify.ContractTests;
using Nodify.Events;
using Nodify.Interactivity;
using Windows.Win32;
using Xunit;

namespace Nodify.Wpf.ContractTests;

public sealed class ItemInteractionContractTests
{
    [Theory]
    [InlineData(SelectionType.Replace, new[] { 0, 1 })]
    [InlineData(SelectionType.Append, new[] { 0, 1, 2 })]
    [InlineData(SelectionType.Remove, new[] { 2 })]
    [InlineData(SelectionType.Invert, new[] { 0, 2 })]
    public Task ReversedMarqueeAppliesModeAtCompletion(SelectionType mode, int[] expected) => StaThread.Run(() =>
    {
        var scene = new ItemInteractionScene();
        var editor = scene.Editor;
        scene.Selection.Add(scene.Nodes[1]);
        scene.Selection.Add(scene.Nodes[2]);
        Assert.True(editor.EnableRealtimeSelection);
        editor.EnableRealtimeSelection = false;
        var callbacks = new List<(bool Selecting, int[] BeforeCommit)>();
        var command = new RecordingCommand(_ => true, _ => callbacks.Add((editor.IsSelecting, scene.SelectedIndices())));
        editor.ItemsSelectStartedCommand = editor.ItemsSelectCompletedCommand = command;

        editor.BeginSelecting(ItemInteractionScenario.MarqueeStart.ToWpfPoint(), mode);
        editor.UpdateSelection(ItemInteractionScenario.MarqueeEnd.ToWpfPoint());
        var area = new Rect(20, 10, 32, 20);
        Assert.Equal(area, editor.SelectedArea);
        Assert.All(scene.Containers, c => Assert.Null(c.IsPreviewingSelection));
        Assert.Equal([1, 2], scene.SelectedIndices());
        editor.EndSelecting();
        Assert.False(editor.IsSelecting);
        Assert.Equal(area, editor.SelectedArea);
        Assert.Equal(expected, scene.SelectedIndices());
        Assert.Equal(expected.Length, editor.SelectedContainersCount);
        Assert.Equal([true, false], callbacks.Select(c => c.Selecting));
        Assert.All(callbacks, c => Assert.Equal([1, 2], c.BeforeCommit));
    });

    [Fact]
    public Task CancelMarqueeDiscardsRealtimePreviewAndRetainsLastArea() => StaThread.Run(() =>
    {
        var scene = new ItemInteractionScene();
        var editor = scene.Editor;
        scene.Selection.Add(scene.Nodes[2]);
        scene.Containers[1].IsSelectable = false;
        editor.EnableRealtimeSelection = true;
        editor.BeginSelecting(ItemInteractionScenario.MarqueeStart.ToWpfPoint(), SelectionType.Replace);
        editor.UpdateSelection(new Vector(-32, -20));
        Assert.True(scene.Containers[0].IsPreviewingSelection);
        Assert.Null(scene.Containers[1].IsPreviewingSelection);
        Assert.False(scene.Containers[2].IsPreviewingSelection);
        Assert.Equal([2], scene.SelectedIndices());
        editor.CancelSelecting();
        Assert.False(editor.IsSelecting);
        Assert.Equal(new Rect(20, 10, 32, 20), editor.SelectedArea);
        Assert.Equal([2], scene.SelectedIndices());
        Assert.All(scene.Containers, c => Assert.Null(c.IsPreviewingSelection));
    });

    [Fact]
    public Task ReplacingSelectedItemsDetachesOldCollectionAndMaintainsFitSemantics() => StaThread.Run(() =>
    {
        var scene = new ItemInteractionScene();
        var editor = scene.Editor;
        scene.Selection.Add(scene.Nodes[0]);
        var replacement = new ObservableCollection<GraphNode> { scene.Nodes[2] };
        editor.SelectedItems = replacement;
        scene.Selection.Add(scene.Nodes[1]);
        Assert.Equal(1, editor.SelectedContainersCount);
        Assert.True(scene.Containers[2].IsSelected);
        var area = new Rect(20, 10, 32, 20);
        editor.SelectArea(area, fit: true);
        Assert.Equal([scene.Nodes[1]], replacement);
        editor.SelectArea(area, fit: false);
        Assert.Contains(scene.Nodes[0], replacement);
        Assert.Contains(scene.Nodes[1], replacement);
        Assert.Equal(2, replacement.Count);
        replacement.Clear();
        Assert.Equal(0, editor.SelectedContainersCount);
        Assert.All(scene.Containers, c => Assert.False(c.IsSelected));
    });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public Task EditorMarqueeCancelsOnEscapeReleaseAndCommitsOnCaptureLoss(bool escape) => StaThread.Run(() =>
    {
        var scene = new ItemInteractionScene();
        var editor = scene.Editor;
        using var source = new HwndSource(new HwndSourceParameters("Nodify input contract")
        {
            Width = 240, Height = 160, WindowStyle = 0
        });
        var savedKeys = new byte[256];
        Assert.True(PInvoke.GetKeyboardState(savedKeys));
        try
        {
            var keys = new byte[256];
            var processor = new InputProcessor();
            processor.AddHandler(new MarqueeInputState(editor));
            editor.InputGestures = new EditorGestures();
            editor.ActualGestures.Editor.Selection.Replace.Value = new KeyGesture(Key.F8);
            Assert.True(PInvoke.SetKeyboardState(keys));
            var down = new KeyEventArgs(Keyboard.PrimaryDevice, source, Environment.TickCount, Key.F8)
            {
                RoutedEvent = Keyboard.KeyDownEvent
            };
            processor.ProcessEvent(down);
            Assert.True(down.Handled, "Remapped selection gesture was not handled.");
            Assert.True(editor.IsSelecting, "Remapped selection gesture did not begin marquee.");
            editor.UpdateSelection(new Point(55, 35));
            if (escape)
            {
                processor.ProcessEvent(new KeyEventArgs(Keyboard.PrimaryDevice, source, Environment.TickCount, Key.Escape)
                {
                    RoutedEvent = Keyboard.KeyDownEvent
                });
                Assert.True(editor.IsSelecting);
                processor.ProcessEvent(new KeyEventArgs(Keyboard.PrimaryDevice, source, Environment.TickCount, Key.Escape)
                {
                    RoutedEvent = Keyboard.KeyUpEvent
                });
                Assert.Empty(scene.Selection);
            }
            else
            {
                processor.ProcessEvent(new MouseEventArgs(Mouse.PrimaryDevice, Environment.TickCount)
                {
                    RoutedEvent = Mouse.LostMouseCaptureEvent
                });
                Assert.Equal([0, 1], scene.SelectedIndices());
            }
            Assert.False(editor.IsSelecting);
        }
        finally
        {
            Assert.True(PInvoke.SetKeyboardState(savedKeys));
        }
    });

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public Task GroupDragAccumulatesGraphDeltaAndSkipsLockedNodes(bool optimized, bool cancel) => StaThread.Run(() =>
    {
        var scene = new ItemInteractionScene();
        var editor = scene.Editor;
        foreach (var node in scene.Nodes)
            scene.Selection.Add(node);
        scene.Containers[2].IsDraggable = false;
        var prior = NodifyEditor.EnableDraggingContainersOptimizations;
        try
        {
            NodifyEditor.EnableDraggingContainersOptimizations = optimized;
            ItemsMovedEventArgs? moved = null;
            editor.ItemsMoved += (sender, e) =>
            {
                Assert.Same(editor, sender);
                Assert.Same(editor, e.Source);
                Assert.False(editor.IsDragging);
                Assert.Null(moved);
                moved = e;
            };
            editor.BeginDragging();
            Assert.True(editor.IsDragging);
            foreach (var (x, y) in ItemInteractionScenario.DragUpdates)
                editor.UpdateDragging(new Vector(x, y));
            Assert.Null(moved);
            Assert.Equal(optimized ? new Point(13, 12) : new Point(23, 2), scene.Nodes[0].Location);
            Assert.Equal(new Point(74, 14), scene.Nodes[2].Location);
            if (cancel)
            {
                editor.CancelDragging();
                Assert.Null(moved);
                Assert.Equal(ItemInteractionScenario.Origins.Select(p => p.ToWpfPoint()), scene.Nodes.Select(n => n.Location));
            }
            else
            {
                editor.EndDragging();
                Assert.NotNull(moved);
                Assert.Equal(new Vector(10, -10), moved.Offset);
                Assert.Equal(scene.Nodes.Take(2).Cast<object>(), moved.Items);
                Assert.Equal(ItemInteractionScenario.Committed.Select(p => p.ToWpfPoint()), scene.Nodes.Select(n => n.Location));
            }
            Assert.False(editor.IsDragging);
        }
        finally
        {
            NodifyEditor.EnableDraggingContainersOptimizations = prior;
        }
    });
}

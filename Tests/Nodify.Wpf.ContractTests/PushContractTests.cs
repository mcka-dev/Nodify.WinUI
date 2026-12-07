using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Nodify.Events;
using Xunit;
using static Nodify.ContractTests.PushScenario;

namespace Nodify.Wpf.ContractTests;

public sealed class PushContractTests
{
    [Theory]
    [InlineData(true, false, true, true)]
    [InlineData(false, false, true, true)]
    [InlineData(true, true, true, true)]
    [InlineData(false, true, true, true)]
    [InlineData(true, true, false, true)]
    [InlineData(false, true, false, true)]
    [InlineData(true, true, true, false)]
    [InlineData(false, true, true, false)]
    public Task PushesSelectedSideAndTerminatesAccordingToCancellationFlags(bool horizontal, bool cancel,
        bool allowPushCancellation, bool allowDraggingCancellation) => StaThread.Run(() =>
    {
        var editor = new NodifyEditor { GridCellSize = GridSize, DisableAutoPanning = true };
        var models = Origins.Select(p => new GraphNode { Location = p.ToWpfPoint() }).ToArray();
        var style = new Style(typeof(ItemContainer));
        style.Setters.Add(new Setter(ItemContainer.LocationProperty, new Binding(nameof(GraphNode.Location))));
        style.Setters.Add(new Setter(FrameworkElement.WidthProperty, 12d));
        style.Setters.Add(new Setter(FrameworkElement.HeightProperty, 12d));
        editor.ItemContainerStyle = style;
        editor.ItemsSource = models;
        var root = new Border { Child = editor };
        root.Measure(new Size(240, 160));
        root.Arrange(new Rect(0, 0, 240, 160));
        root.UpdateLayout();
        editor.ZoomAtPosition(2, default);
        var locked = (ItemContainer)editor.ItemContainerGenerator.ContainerFromIndex(2);
        locked.IsDraggable = false;
        var moves = new List<ItemsMovedEventArgs>();
        editor.ItemsMoved += (_, args) =>
        {
            Assert.True(editor.IsPushingItems);
            Assert.False(editor.IsDragging);
            moves.Add(args);
        };
        bool previousPushCancellation = NodifyEditor.AllowPushItemsCancellation;
        bool previousDragCancellation = NodifyEditor.AllowDraggingCancellation;
        try
        {
            NodifyEditor.AllowPushItemsCancellation = allowPushCancellation;
            NodifyEditor.AllowDraggingCancellation = allowDraggingCancellation;
            var orientation = horizontal ? Orientation.Horizontal : Orientation.Vertical;
            editor.BeginPushingItems(Start.ToWpfPoint(), orientation);
            Assert.True(editor.IsPushingItems);
            Assert.True(editor.IsDragging);
            Assert.Equal(orientation, editor.PushedAreaOrientation);
            Assert.Equal(horizontal ? new Rect(10, -100, 0, 280) : new Rect(-100, 20, 320, 0), editor.PushedArea);
            editor.BeginPushingItems(new Point(-100, -100), horizontal ? Orientation.Vertical : Orientation.Horizontal);
            Assert.Equal(orientation, editor.PushedAreaOrientation);
            Update(0);
            Assert.Equal(horizontal ? new Rect(10, -100, 10, 280) : new Rect(-100, 20, 320, 20), editor.PushedArea);
            Update(1);
            Assert.Equal(horizontal ? new Rect(-10, -100, 2, 280) : new Rect(-100, -10, 320, 2), editor.PushedArea);
            editor.ViewportLocation = ViewportAfterPan.ToWpfPoint();
            Assert.Equal(horizontal ? new Rect(-10, -75, 2, 280) : new Rect(-130, -10, 320, 2), editor.PushedArea);
            Update(2);
            Assert.Equal(horizontal ? new Rect(10, -75, 20, 280) : new Rect(-130, 20, 320, 30), editor.PushedArea);
            Assert.Equal(Origins.Select(p => p.ToWpfPoint()), models.Select(model => model.Location));

            if (cancel)
                editor.CancelPushingItems();
            else
                editor.EndPushingItems();

            bool committed = !cancel || !allowPushCancellation || !allowDraggingCancellation;
            var expected = committed ? horizontal ? HorizontalCommit : VerticalCommit : Origins;
            Assert.Equal(expected.Select(p => p.ToWpfPoint()), models.Select(model => model.Location));
            Assert.False(editor.IsDragging);
            Assert.False(editor.IsPushingItems);
            Assert.Equal(default, editor.PushedArea);
            if (committed)
            {
                var moved = Assert.Single(moves);
                Assert.Equal(horizontal ? new Vector(20, 0) : new Vector(0, 30), moved.Offset);
                Assert.Equal(new object[] { models[1], models[3] }, moved.Items);
            }
            else
                Assert.Empty(moves);
        }
        finally
        {
            NodifyEditor.AllowPushItemsCancellation = previousPushCancellation;
            NodifyEditor.AllowDraggingCancellation = previousDragCancellation;
        }

        void Update(int step)
        {
            var (x, y) = Updates[step];
            editor.UpdatePushedArea(new Vector(x, y));
        }
    });
}

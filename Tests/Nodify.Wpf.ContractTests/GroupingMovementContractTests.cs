using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Nodify.Events;
using Nodify.Interactivity;
using Windows.Win32;
using Xunit;
using static Nodify.ContractTests.GroupingScenario;

namespace Nodify.Wpf.ContractTests;

public sealed class GroupingMovementContractTests
{
    [Theory]
    [InlineData(GroupingMovementMode.Group, false, false)]
    [InlineData(GroupingMovementMode.Group, false, true)]
    [InlineData(GroupingMovementMode.Self, false, false)]
    [InlineData(GroupingMovementMode.Self, true, false)]
    [InlineData(GroupingMovementMode.Group, true, false)]
    public Task HeaderPreparesTheMovingSetAndRestoresMovementMode(GroupingMovementMode mode, bool shift, bool cancel) =>
        StaThread.Run(() =>
        {
            using var source = new HwndSource(new HwndSourceParameters("Nodify grouping contract")
            {
                Width = 400, Height = 240, WindowStyle = 0
            });
            var editor = new NodifyEditor { InputGestures = new EditorGestures(), DisableAutoPanning = true };
            var models = Origins.Select(p => new GraphNode { Location = p.ToWpfPoint() }).ToArray();
            var containers = new ItemContainer[models.Length];
            var group = new GroupingNode { Header = "Outer", ActualSize = new Size(Sizes[0].Width, Sizes[0].Height), MovementMode = mode };
            var nested = new GroupingNode { Header = "Inner", ActualSize = new Size(Sizes[1].Width, Sizes[1].Height) };
            for (int i = 0; i < containers.Length; i++)
            {
                var container = containers[i] = new ItemContainer(editor)
                {
                    DataContext = models[i],
                    IsDraggable = i != 3,
                    RenderTransform = new TranslateTransform()
                };
                if (i < 2)
                    container.Content = i == 0 ? group : nested;
                else
                    (container.Width, container.Height) = Sizes[i];
                container.SetBinding(ItemContainer.LocationProperty, new Binding(nameof(GraphNode.Location)) { Mode = BindingMode.TwoWay });
                editor.Items.Add(container);
            }
            source.RootVisual = editor;
            editor.UpdateLayout();
            editor.Dispatcher.Invoke(() => { }, DispatcherPriority.Loaded);
            group.ApplyTemplate();
            var header = Assert.IsAssignableFrom<FrameworkElement>(group.Template.FindName("PART_Header", group));
            Assert.True(group.IsLoaded);
            Assert.Equal(new Size(200, 30), containers[0].DesiredSizeForSelection);
            group.ToggleContentSelection();
            Assert.Equal(new[] { 0, 1, 2, 3 }, SelectedIndices());
            group.ToggleContentSelection();
            Assert.Equal(new[] { 0 }, SelectedIndices());
            editor.UnselectAll();

            var keys = new byte[256];
            Assert.True(PInvoke.GetKeyboardState(keys));
            try
            {
                var pressed = new byte[256];
                pressed[1] = 0x80;
                if (shift)
                {
                    pressed[0x10] = 0x80;
                    pressed[KeyInterop.VirtualKeyFromKey(Key.LeftShift)] = 0x80;
                }
                Assert.True(PInvoke.SetKeyboardState(pressed));
                header.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left)
                {
                    RoutedEvent = Mouse.MouseDownEvent
                });
            }
            finally
            {
                Assert.True(PInvoke.SetKeyboardState(keys));
                Mouse.Capture(null);
            }
            Assert.Equal(mode, group.MovementMode);
            var selected = SelectedIndices();
            bool moveGroup = (mode == GroupingMovementMode.Group) != shift;
            Assert.Equal(moveGroup ? new[] { 0, 1, 2, 3 } : new[] { 0 }, selected);

            ItemsMovedEventArgs? moved = null;
            editor.ItemsMoved += (_, e) => moved = e;
            containers[0].BeginDragging();
            editor.UpdateDragging(new Vector(Delta.X, Delta.Y));
            if (cancel)
                editor.CancelDragging();
            else
                editor.EndDragging();

            var movingIndices = selected.Where(i => containers[i].IsDraggable).ToArray();
            for (int i = 0; i < models.Length; i++)
            {
                var (x, y) = Origins[i];
                var expected = !cancel && movingIndices.Contains(i) ? new Point(x + Delta.X, y + Delta.Y) : new Point(x, y);
                Assert.Equal(expected, models[i].Location);
            }
            if (cancel)
                Assert.Null(moved);
            else
            {
                Assert.NotNull(moved);
                Assert.Equal(new Vector(Delta.X, Delta.Y), moved.Offset);
                Assert.True(moved.Items.ToHashSet().SetEquals(movingIndices.Select(i => models[i])));
            }
            Assert.False(editor.IsDragging);

            int[] SelectedIndices() => Enumerable.Range(0, containers.Length).Where(i => containers[i].IsSelected).ToArray();
        });
}

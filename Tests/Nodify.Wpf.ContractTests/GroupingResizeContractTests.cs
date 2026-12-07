using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Nodify.Events;
using Xunit;

namespace Nodify.Wpf.ContractTests;

public sealed class GroupingResizeContractTests
{
    [Fact]
    public Task ResizeSnapsClampsAndRoutesTheCommittedSize() => StaThread.Run(() =>
    {
        using var source = new HwndSource(new HwndSourceParameters("Nodify grouping resize")
        {
            Width = 400, Height = 240, WindowStyle = 0
        });
        var editor = new NodifyEditor { GridCellSize = 10 };
        var content = new Border { Width = 156, Height = 18 };
        var initial = new Size(160, 80);
        var model = new GroupingSizeSource { Size = initial };
        var group = new GroupingNode { Header = "Group", Content = content };
        group.SetBinding(GroupingNode.ActualSizeProperty, new Binding(nameof(GroupingSizeSource.Size)) { Source = model });
        var item = new ItemContainer(editor) { Content = group, RenderTransform = new TranslateTransform() };
        editor.Items.Add(item);
        source.RootVisual = editor;
        editor.UpdateLayout();
        editor.Dispatcher.Invoke(() => { }, DispatcherPriority.Loaded);
        var thumb = Assert.IsType<Thumb>(group.Template.FindName("PART_ResizeThumb", group));
        var header = Assert.IsAssignableFrom<FrameworkElement>(group.Template.FindName("PART_Header", group));
        var minimum = new Size(content.DesiredSize.Width, header.ActualHeight + thumb.ActualHeight + content.DesiredSize.Height);
        var trace = new List<string>();
        group.ResizeStarted += (_, args) =>
        {
            Assert.Equal(args.PreviousSize, args.NewSize);
            Assert.Same(group, args.OriginalSource);
            trace.Add("start-local");
        };
        editor.AddHandler(GroupingNode.ResizeStartedEvent, new ResizeEventHandler((_, _) => trace.Add("start-parent")));
        group.ResizeStartedCommand = new RecordingCommand(_ => true, value =>
        {
            Assert.Equal(group.ActualSize, Assert.IsType<Size>(value));
            trace.Add("start-command");
        });
        group.ResizeCompleted += (_, args) =>
        {
            Assert.Equal(initial, args.PreviousSize);
            Assert.Equal(group.ActualSize, args.NewSize);
            args.Handled = true;
            trace.Add("complete-local");
        };
        editor.AddHandler(GroupingNode.ResizeCompletedEvent, new ResizeEventHandler((_, _) => trace.Add("complete-parent")));
        editor.AddHandler(GroupingNode.ResizeCompletedEvent, new ResizeEventHandler((_, _) => trace.Add("complete-observer")), true);
        group.ResizeCompletedCommand = new RecordingCommand(_ => true, _ => trace.Add("complete-command"));

        thumb.RaiseEvent(new DragStartedEventArgs(0, 0) { RoutedEvent = Thumb.DragStartedEvent });
        Delta(37, 26);
        Assert.Equal(190, group.ActualWidth);
        Assert.Equal(100, group.ActualHeight);
        Assert.Equal(initial, group.ActualSize);
        Assert.Equal(initial, model.Size);
        Delta(-150, -150);
        Assert.Equal(minimum, group.RenderSize);
        thumb.RaiseEvent(new DragCompletedEventArgs(0, 0, false) { RoutedEvent = Thumb.DragCompletedEvent });
        Assert.Equal(group.RenderSize, group.ActualSize);
        Assert.Equal(group.ActualSize, model.Size);
        Assert.Equal(["start-local", "start-parent", "start-command", "complete-local", "complete-observer"], trace);

        group.CanResize = false;
        editor.UpdateLayout();
        Assert.Equal(Visibility.Collapsed, thumb.Visibility);
        var committed = group.ActualSize;
        Delta(100, 100);
        Assert.Equal(committed, group.RenderSize);

        void Delta(double x, double y)
        {
            thumb.RaiseEvent(new DragDeltaEventArgs(x, y) { RoutedEvent = Thumb.DragDeltaEvent });
            editor.UpdateLayout();
        }
    });
}

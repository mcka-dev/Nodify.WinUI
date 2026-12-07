using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;
using Nodify;
using Nodify.Events;
using Windows.Foundation;
using ItemContainer = Nodify.ItemContainer;

namespace ContractClient;

public sealed partial class ContractView
{
    private async Task VerifyGroupingResizeAsync(Window window, bool nativeInput)
    {
        var editor = new NodifyEditor
        {
            Width = 260,
            Height = 158,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            DisableAutoPanning = true,
            GridCellSize = 10
        };
        var initial = new Size(160, 80);
        var model = new GroupingSizeModel { Size = initial };
        var group = new GroupingNode
        {
            Header = "Group",
            Content = new Border { Width = 156, Height = 18 },
            DataContext = model
        };
        group.SetBinding(GroupingNode.ActualSizeProperty, new Binding
        {
            Path = new PropertyPath(nameof(GroupingSizeModel.Size)),
            Mode = BindingMode.TwoWay
        });
        var item = new ItemContainer { Content = group };
        editor.Items.Add(item);
        Host.Children.Add(editor);
        try
        {
            await WaitForAsync(() => group.IsLoaded && group.ActualSize == initial, "Grouping resize binding");
            var thumb = FindVisual<Thumb>(group, element => element.Name == "PART_ResizeThumb");
            group.CanResize = false;
            Require(thumb.Visibility == Visibility.Collapsed, "The disabled resize grip is still visible.");
            group.CanResize = true;
            group.ResizeThumbTemplate = (ControlTemplate)Resources["ResizeProbeTemplate"];
            await WaitForAsync(() => thumb.ActualWidth >= 24, "The custom grip was not laid out");
            _ = FindVisual<Border>(thumb, element => element.Name == "CustomResizeGrip");
            model.Size = new Size(170, 90);
            try
            {
                await WaitForAsync(() => group.ActualSize == model.Size && Math.Abs(group.ActualWidth - 170) < 1 &&
                    Math.Abs(group.ActualHeight - 90) < 1, "Resize model-to-view binding");
            }
            catch (TimeoutException error)
            {
                throw new InvalidOperationException($"Model {model.Size}, ActualSize {group.ActualSize}, layout {group.RenderSize}.", error);
            }
            model.Size = initial;
            await WaitForAsync(() => group.ActualWidth == 160 && group.ActualHeight == 80, "Resize reset size");
            Console.WriteLine("PASS group resize template, CanResize, model-to-view size");
            if (!nativeInput)
                return;

            var trace = new List<string>();
            Size previous = default;
            Size startedParameter = default;
            Size completedParameter = default;
            bool suppressCompleted = true;
            ResizeEventArgs? result = null;
            group.ResizeStarted += (_, args) =>
            {
                Require(args.PreviousSize == previous && args.NewSize == previous && args.Source == group,
                    "ResizeStarted did not report the size at pointer capture.");
                trace.Add("start-local");
            };
            ResizeEventHandler removed = (_, _) => trace.Add("removed");
            GroupingNode.AddResizeStartedHandler(editor, removed);
            GroupingNode.RemoveResizeStartedHandler(editor, removed);
            GroupingNode.AddResizeStartedHandler(editor, (_, _) => trace.Add("start-parent"));
            group.ResizeStartedCommand = new RelayCommand<object>(value =>
            {
                startedParameter = (Size)value!;
                trace.Add("start-command");
            });
            group.ResizeCompleted += (_, args) =>
            {
                trace.Add("complete-local");
                args.Handled = suppressCompleted;
                result = args;
            };
            GroupingNode.AddResizeCompletedHandler(editor, (_, _) => trace.Add("complete-parent"));
            GroupingNode.AddResizeCompletedHandler(Host, (_, _) => trace.Add("complete-observer"), true);
            group.ResizeCompletedCommand = new RelayCommand<object>(value =>
            {
                completedParameter = (Size)value!;
                trace.Add("complete-command");
            });

            await ResizeAsync(37, 26, new Size(190, 100));
            Require(trace.SequenceEqual(new[] { "start-local", "start-parent", "start-command", "complete-local", "complete-observer" }),
                $"Resize event and handled command order: {string.Join(", ", trace)}");

            trace.Clear();
            suppressCompleted = false;
            var header = FindVisual<FrameworkElement>(group, element => element.Name == "PART_Header");
            var content = FindVisual<FrameworkElement>(group, element => element.Name == "PART_Content");
            var minimum = new Size(156, header.ActualHeight + thumb.ActualHeight + content.DesiredSize.Height);
            await ResizeAsync(-140, -72, minimum);
            Require(completedParameter == minimum &&
                trace.SequenceEqual(new[] { "start-local", "start-parent", "start-command", "complete-local", "complete-parent", "complete-observer", "complete-command" }),
                $"Resize completion command order or parameter: {string.Join(", ", trace)}");

            model.Size = new Size(180, 90);
            await WaitForAsync(() => group.ActualSize == model.Size && Math.Abs(group.ActualWidth - 180) < 1 &&
                Math.Abs(group.ActualHeight - 90) < 1, "Resize binding after two native drags");
            Require(!editor.IsDragging && item.Location == default, "The resize gesture moved the entire group.");
            Console.WriteLine("PASS native group resize, grid, minimum, routed commands and two-way size binding");

            async Task ResizeAsync(double dx, double dy, Size expected)
            {
                previous = group.ActualSize;
                result = null;
                var grip = new Point(thumb.ActualWidth / 2, thumb.ActualHeight / 2);
                var from = NativePointer.ToScreen(window, thumb, grip);
                var to = NativePointer.ToScreen(window, thumb, new Point(grip.X + dx, grip.Y + dy));
                await NativePointer.DragAsync(window, from, to, false, () => thumb.IsDragging,
                    () => Math.Abs(group.Width - expected.Width) < 1 && Math.Abs(group.Height - expected.Height) < 1,
                    () =>
                    {
                        Require(group.ActualSize == previous && model.Size == previous, "Resize committed before pointer release.");
                        return Task.CompletedTask;
                    });
                await WaitForAsync(() => result != null && model.Size == group.ActualSize, "Committed resize TwoWay update");
                Require(result?.PreviousSize == previous && result.NewSize == expected && startedParameter == previous &&
                    group.ActualSize == expected && model.Size == expected,
                    $"Expected {previous} -> {expected}, got {result?.PreviousSize} -> {result?.NewSize}; model is {model.Size}.");
            }
        }
        finally
        {
            Host.Children.Remove(editor);
        }
    }
}

using System.Collections.ObjectModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;
using Nodify;
using Nodify.Events;
using Nodify.Interactivity;
using Windows.Foundation;
using Windows.Win32.UI.Input.KeyboardAndMouse;
using ItemContainer = Nodify.ItemContainer;
using static Nodify.ContractTests.GroupingScenario;

namespace ContractClient;

public sealed partial class ContractView
{
    private async Task VerifyGroupingAsync(Window window, bool nativeInput)
    {
        var editor = new NodifyEditor
        {
            Width = 320,
            Height = 160,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            ViewportLocation = new Point(-40, -20),
            InputGestures = new EditorGestures(),
            DisableAutoPanning = true
        };
        var models = Origins.Select(p => new NodeViewModel { Location = ToPoint(p) }).ToArray();
        var nodes = models.Select((model, i) => new ItemContainer { DataContext = model, IsDraggable = i != 3 }).ToArray();
        var group = new GroupingNode { Header = "Outer", ActualSize = new Size(Sizes[0].Width, Sizes[0].Height) };
        var nested = new GroupingNode { Header = "Inner", ActualSize = new Size(Sizes[1].Width, Sizes[1].Height) };
        nodes[0].Content = group;
        nodes[1].Content = nested;
        for (int i = 0; i < nodes.Length; i++)
        {
            if (i >= 2)
                (nodes[i].Width, nodes[i].Height) = Sizes[i];
            nodes[i].SetBinding(ItemContainer.LocationProperty, new Binding
            {
                Path = new PropertyPath(nameof(NodeViewModel.Location)),
                Mode = BindingMode.TwoWay
            });
        }
        // Add both groups after the ordinary nodes to verify that z-order, not insertion order, keeps nodes clickable.
        foreach (var node in nodes.Skip(2).Concat(nodes.Take(2)))
            editor.Items.Add(node);
        var selection = new ObservableCollection<ItemContainer>();
        editor.SelectedItems = selection;
        Host.Children.Add(editor);
        try
        {
            await WaitForAsync(() => group.IsLoaded && nodes[0].DesiredSizeForSelection.HasValue, "Grouping header layout");
            var header = FindVisual<FrameworkElement>(group, element => element.Name == "PART_Header");
            var contentHit = FindVisual<FrameworkElement>(group, element => element.Name == "PART_Content");
            double physicalPixel = 1 / editor.XamlRoot.RasterizationScale;
            Require(nodes[0].DesiredSizeForSelection is { } selectionSize && selectionSize.Width == 200 &&
                Math.Abs(selectionSize.Height - 30) <= physicalPixel && Math.Abs(header.ActualHeight - 30) <= physicalPixel,
                "The header did not define the grouping node's selection bounds.");
            Require(Canvas.GetZIndex(nodes[0]) < Canvas.GetZIndex(nodes[2]), "The group did not transfer its z-order to the container.");
            var insideNode = nodes[2].TransformToVisual(window.Content).TransformPoint(new Point(8, 8));
            Require(VisualTreeHelper.FindElementsInHostCoordinates(insideNode, editor).First(element => element is ItemContainer) == nodes[2],
                "The group intercepts input intended for a foreground node.");

            group.IsContentHitTestVisible = false;
            Require(!((UIElement)VisualTreeHelper.GetParent(contentHit)).IsHitTestVisible && header.IsHitTestVisible,
                "Disabling the background's hit-test also disabled the group header.");
            group.IsContentHitTestVisible = true;
            group.ToggleContentSelection();
            CheckSelection(0, 1, 2, 3);
            group.ToggleContentSelection();
            CheckSelection(0);
            Console.WriteLine("PASS grouping node layout, header bounds, background hit-testing and content selection");
            if (!nativeInput)
                return;

            var moves = new List<ItemsMovedEventArgs>();
            editor.ItemsMoved += (_, args) => moves.Add(args);
            foreach (var (mode, shift, cancel) in new[]
            {
                (GroupingMovementMode.Group, false, false), (GroupingMovementMode.Group, false, true),
                (GroupingMovementMode.Self, false, false), (GroupingMovementMode.Self, true, false),
                (GroupingMovementMode.Group, true, false)
            })
            {
                for (int i = 0; i < models.Length; i++)
                    models[i].Location = ToPoint(Origins[i]);
                selection.Clear();
                moves.Clear();
                group.MovementMode = mode;
                editor.UpdateLayout();
                var start = NativePointer.ToScreen(window, header, new Point(16, 12));
                var threshold = NativePointer.ToScreen(window, header, new Point(32, 12));
                var end = NativePointer.ToScreen(window, header, new Point(32 + Delta.X, 12 + Delta.Y));
                bool moveContents = (mode == GroupingMovementMode.Group) != shift;
                var moving = moveContents ? new[] { 0, 1, 2 } : new[] { 0 };
                await NativePointer.DragGroupAsync(window, start, threshold, end, shift,
                    () => nodes[0].PointerCaptures is { Count: > 0 }, () => editor.IsDragging,
                    () => nodes[0].Translation.X == Delta.X,
                    async () =>
                    {
                        CheckSelection(moveContents ? new[] { 0, 1, 2, 3 } : new[] { 0 });
                        Require(group.MovementMode == mode, "The modifier changed the saved movement mode.");
                        for (int i = 0; i < nodes.Length; i++)
                        {
                            float offset = moving.Contains(i) ? (float)Delta.X : 0;
                            Require(nodes[i].Translation.X == offset && models[i].Location == ToPoint(Origins[i]),
                                "Preview moved the wrong node or wrote to the model before completion.");
                        }
                        if (cancel)
                            await NativePointer.PressKeyAsync(window, end, VIRTUAL_KEY.VK_ESCAPE, null,
                                () => !editor.IsDragging, "Cancel grouped drag");
                    });
                await WaitForAsync(() => !editor.IsDragging, "Finish grouped drag");
                for (int i = 0; i < models.Length; i++)
                {
                    var (x, y) = Origins[i];
                    var expected = !cancel && moving.Contains(i) ? new Point(x + Delta.X, y + Delta.Y) : new Point(x, y);
                    Require(models[i].Location == expected && nodes[i].Location == expected && nodes[i].Translation.X == 0,
                        $"Group drag {mode} (Shift={shift}, cancelled={cancel}) moved item {i} to {models[i].Location}, expected {expected}.");
                }
                Require(cancel ? moves.Count == 0 : moves.Count == 1 && moves[0].Offset == ToPoint(Delta) &&
                    moves[0].Items.ToHashSet().SetEquals(moving.Select(i => models[i])), "Group drag ItemsMoved differs from WPF.");
            }
            Console.WriteLine("PASS native Group/Self and Shift movement, nested and locked nodes, ItemsMoved and rollback");

            for (int i = 0; i < models.Length; i++)
                models[i].Location = ToPoint(Origins[i]);
            editor.UpdateLayout();
            selection.Clear();
            selection.Add(nodes[0]);
            Require(nodes[0].Focus(FocusState.Programmatic), "Could not focus the grouping container.");
            var overHeader = NativePointer.ToScreen(window, header, new Point(16, 12));
            await NativePointer.PressKeyAsync(window, overHeader, VIRTUAL_KEY.VK_SPACE, VIRTUAL_KEY.VK_CONTROL,
                () => selection.Count == 4, "Select group content using Ctrl+Space");
            CheckSelection(0, 1, 2, 3);
            await NativePointer.PressKeyAsync(window, overHeader, VIRTUAL_KEY.VK_RETURN, VIRTUAL_KEY.VK_CONTROL,
                () => selection.Count == 1, "Deselect group content using Ctrl+Enter");
            CheckSelection(0);
            Console.WriteLine("PASS native grouping content selection shortcuts");

            void CheckSelection(params int[] indices)
            {
                Require(selection.ToHashSet().SetEquals(indices.Select(index => nodes[index])) &&
                    nodes.Where(node => node.IsSelected).ToHashSet().SetEquals(selection),
                    $"Unexpected grouping selection: {string.Join(", ", selection.Select(node => Array.IndexOf(nodes, node)))}.");
            }
        }
        finally
        {
            Host.Children.Remove(editor);
        }
    }
}

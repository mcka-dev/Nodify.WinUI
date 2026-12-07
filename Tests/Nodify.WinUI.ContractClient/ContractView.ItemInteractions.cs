using System.Collections.ObjectModel;
using Microsoft.UI.Xaml;
using Nodify;
using Nodify.ContractTests;
using Nodify.Events;
using Windows.Foundation;
using Windows.Win32.UI.Input.KeyboardAndMouse;
using ItemContainer = Nodify.ItemContainer;
using static Nodify.ContractTests.ItemInteractionScenario;

namespace ContractClient;

public sealed partial class ContractView
{
    private async Task VerifyItemInteractionsAsync(Window window, bool nativeInput)
    {
        await VerifyIndependentSelectionAsync();
        var models = Origins.Select(p => new NodeViewModel { Location = ToPoint(p) }).ToArray();
        var selected = new ObservableCollection<NodeViewModel> { models[1], models[2] };
        var editor = new BoundNodeEditor
        {
            Width = 240,
            Height = 140,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            ItemsSource = models,
            SelectedItems = selected,
            ViewportZoom = 2,
            GridCellSize = GridSize
        };
        Host.Children.Add(editor);
        try
        {
            await WaitForAsync(() => editor.IsLoaded && editor.ContainerFromIndex(2) is ItemContainer, "Generating nodes for selection");
            var nodes = models.Select(model => (ItemContainer)editor.ContainerFromItem(model)).ToArray();
            foreach (var node in nodes)
                node.Width = node.Height = NodeSize;
            editor.UpdateLayout();
            CheckSelection(false, true, true);
            var oldSelection = selected;
            selected = new ObservableCollection<NodeViewModel> { models[2] };
            editor.SelectedItems = selected;
            oldSelection.Clear();
            CheckSelection(false, false, true);
            editor.SelectArea(new Rect(20, 10, 32, 20), fit: true);
            CheckSelection(false, true, false);
            foreach (var mode in new[] { SelectionType.Replace, SelectionType.Append, SelectionType.Remove, SelectionType.Invert })
            {
                selected.Clear();
                selected.Add(models[1]);
                selected.Add(models[2]);
                editor.BeginSelecting(ToPoint(MarqueeStart), mode);
                editor.UpdateSelection(ToPoint(MarqueeEnd));
                Require(editor.SelectedArea == new Rect(20, 10, 32, 20), "Reverse marquee bounds differ from WPF.");
                editor.EndSelecting();
                bool b = mode is SelectionType.Replace or SelectionType.Append;
                CheckSelection(mode != SelectionType.Remove, b, mode != SelectionType.Replace);
            }
            editor.BeginSelecting(ToPoint(MarqueeStart));
            editor.UpdateSelection(ToPoint(MarqueeEnd));
            editor.CancelSelecting();
            CheckSelection(true, false, true);
            Console.WriteLine("PASS WPF marquee modes, reverse bounds, cancellation and observable VM selection");

            selected.Add(models[1]);
            nodes[2].IsDraggable = false;
            int moves = 0;
            ItemsMovedEventArgs? moved = null;
            editor.ItemsMoved += (_, args) =>
            {
                Require(!editor.IsDragging && ReferenceEquals(args.Source, editor), "ItemsMoved source or state differs from WPF.");
                moved = args;
                moves++;
            };
            bool originalOptimization = NodifyEditor.EnableDraggingContainersOptimizations;
            try
            {
                foreach (bool optimized in new[] { false, true })
                {
                    NodifyEditor.EnableDraggingContainersOptimizations = optimized;
                    for (int i = 0; i < nodes.Length; i++)
                        models[i].Location = ToPoint(Origins[i]);
                    foreach (bool cancel in new[] { true, false })
                    {
                        moved = null;
                        editor.BeginDragging();
                        foreach (var delta in DragUpdates)
                            editor.UpdateDragging(ToPoint(delta));
                        Require(models[0].Location == (optimized ? ToPoint(Origins[0]) : new Point(23, 2)), "Bound model during drag differs from WPF.");
                        if (cancel)
                            editor.CancelDragging();
                        else
                            editor.EndDragging();
                        var expected = cancel ? Origins : Committed;
                        Require(!editor.IsDragging && (cancel ? moved == null : moved?.Offset == new Point(10, -10) &&
                            moved.Items.SequenceEqual(models.Take(2))), "ItemsMoved payload differs from WPF.");
                        for (int i = 0; i < nodes.Length; i++)
                            Require(nodes[i].Location == ToPoint(expected[i]) && models[i].Location == nodes[i].Location, "Group drag or model binding differs from WPF.");
                    }
                }
            }
            finally
            {
                NodifyEditor.EnableDraggingContainersOptimizations = originalOptimization;
            }
            Require(moves == 2, "Unexpected number of completed moves.");
            Console.WriteLine("PASS WPF group drag deltas, grid correction, locked node and cancellation");
            if (nativeInput)
            {
                for (int i = 0; i < nodes.Length; i++)
                    models[i].Location = ToPoint(Origins[i]);
                editor.UpdateLayout();
                selected.Clear();
                var from = NativePointer.ToScreen(window, editor, new Point(104, 60));
                var to = NativePointer.ToScreen(window, editor, new Point(40, 20));
                await NativePointer.DragAsync(window, from, to, false, () => editor.IsSelecting, () => editor.SelectedArea.Width >= 30);
                CheckSelection(true, true, false);
                Console.WriteLine("PASS native replace selection");

                selected.Add(models[2]);
                await NativePointer.DragAsync(window, from, to, false, () => editor.IsSelecting, () => editor.SelectedArea.Width >= 30,
                    () => NativePointer.PressKeyAsync(window, to, VIRTUAL_KEY.VK_ESCAPE, null, () => !editor.IsSelecting, "Cancel captured marquee"));
                CheckSelection(true, true, true);
                selected.Clear();
                await NativePointer.DragAsync(window, from, to, false, () => editor.IsSelecting, () => editor.SelectedArea.Width >= 30,
                    async () =>
                    {
                        editor.ReleasePointerCaptures();
                        await WaitForAsync(() => !editor.IsSelecting, "Commit marquee after capture loss");
                    });
                CheckSelection(true, true, false);
                selected.Add(models[2]);
                var grip = NativePointer.ToScreen(window, nodes[0], new Point(5, 5));
                var drop = NativePointer.ToScreen(window, editor, new Point(146, 76));
                await NativePointer.DragAsync(window, grip, drop, false, () => nodes[0].PointerCaptures?.Count > 0, () => editor.IsDragging,
                    () => NativePointer.PressKeyAsync(window, drop, VIRTUAL_KEY.VK_ESCAPE, null, () => !editor.IsDragging, "Cancel captured group drag"));
                Require(moves == 2 && models[0].Location == ToPoint(Origins[0]) && models[1].Location == ToPoint(Origins[1]),
                    "Escape committed a group drag.");
                await NativePointer.DragAsync(window, grip, drop, false, () => nodes[0].PointerCaptures?.Count > 0, () => editor.IsDragging,
                    async () =>
                    {
                        nodes[0].ReleasePointerCaptures();
                        await WaitForAsync(() => !editor.IsDragging, "Finish group drag after capture loss");
                    });
                await WaitForAsync(() => !editor.IsDragging && moves == 3, "Commit selected group");
                Require(models[0].Location.X > Origins[0].X && models[1].Location.X - models[0].Location.X == 30 &&
                    models[1].Location.Y == models[0].Location.Y && models[2].Location == ToPoint(Origins[2]), "Native group movement lost selection or grid alignment.");
                Console.WriteLine("PASS native marquee, Escape and group drag at 200% zoom");
                await VerifyMarqueeAutoPanAsync(window, editor);
            }

            void CheckSelection(params bool[] expected)
            {
                for (int i = 0; i < nodes.Length; i++)
                    Require(nodes[i].IsSelected == expected[i] && selected.Contains(models[i]) == expected[i],
                        $"Selection of item {i} differs between editor, list or WPF.");
                Require(selected.Count == expected.Count(value => value), "Duplicate or stale item in the selected list.");
            }
        }
        finally
        {
            Host.Children.Remove(editor);
        }
    }

    private static async Task VerifyMarqueeAutoPanAsync(Window window, NodifyEditor editor)
    {
        editor.AutoPanSpeed = 4;
        var start = NativePointer.ToScreen(window, editor, new Point(166, 90));
        foreach (var (position, dx, dy) in new[]
        {
            (new Point(236, 70), 1, 0), (new Point(4, 70), -1, 0),
            (new Point(120, 4), 0, -1), (new Point(120, 136), 0, 1)
        })
        {
            editor.ViewportLocation = default;
            var end = NativePointer.ToScreen(window, editor, position);
            await NativePointer.DragAsync(window, start, end, false, () => editor.IsSelecting, () => editor.SelectedArea.Width > 0,
                async () =>
                {
                    var origin = editor.ViewportLocation;
                    await WaitForAsync(() => (editor.ViewportLocation.X - origin.X) * dx + (editor.ViewportLocation.Y - origin.Y) * dy >= 2,
                        "Continue marquee auto-scroll with a stationary pointer");
                    var area = editor.SelectedArea;
                    if (dx != 0)
                        Require(Math.Abs((dx > 0 ? area.Right : area.Left) - editor.MouseLocation.X) < 0.001, "Horizontal marquee did not follow auto-scroll.");
                    if (dy != 0)
                        Require(Math.Abs((dy > 0 ? area.Bottom : area.Top) - editor.MouseLocation.Y) < 0.001, "Vertical marquee did not follow auto-scroll.");
                });
            var stopped = editor.ViewportLocation;
            await Task.Delay(60);
            Require(editor.ViewportLocation == stopped && !editor.IsSelecting, "Releasing the marquee left auto-scroll active.");
        }
        Console.WriteLine("PASS captured marquee auto-scroll at all four edges and stop on release");
    }
}

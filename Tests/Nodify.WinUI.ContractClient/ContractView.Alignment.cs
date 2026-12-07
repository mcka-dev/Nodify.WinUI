using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;
using Nodify;
using Windows.Foundation;
using ItemContainer = Nodify.ItemContainer;
using static Nodify.ContractTests.AlignmentScenario;

namespace ContractClient;

public sealed partial class ContractView
{
    private async Task VerifyAlignmentAsync()
    {
        var models = Origins.Select(location => new NodeViewModel { Location = ToPoint(location) }).ToArray();
        var editor = new BoundNodeEditor
        {
            Width = 240,
            Height = 140,
            ViewportZoom = 2,
            GridCellSize = 10,
            ItemsSource = models,
            SelectedItems = new ObservableCollection<NodeViewModel>(models.Take(2))
        };
        Host.Children.Add(editor);
        try
        {
            await WaitForAsync(() => editor.IsLoaded && editor.ContainerFromIndex(2) is ItemContainer, "Alignment scene layout");
            var nodes = models.Select(model => (ItemContainer)editor.ContainerFromItem(model)).ToArray();
            for (int i = 0; i < nodes.Length; i++)
                (nodes[i].Width, nodes[i].Height) = Sizes[i];
            nodes[1].IsDraggable = false;
            editor.UpdateLayout();
            // Layout rounding occurs in graph space before the visual is scaled.
            double visualTolerance = editor.ViewportZoom / (2 * editor.XamlRoot.RasterizationScale) + 0.0001;

            var trace = new List<(string Event, bool Dragging, bool Bulk)>();
            var modelChanges = new List<int>();
            int moved = 0;
            editor.ItemsMoved += (_, _) => moved++;
            editor.ItemsDragStartedCommand = new RelayCommand(() => Record("start"));
            editor.ItemsDragCompletedCommand = new RelayCommand(() => Record("complete"));
            for (int i = 0; i < nodes.Length; i++)
            {
                int index = i;
                nodes[i].LocationChanged += (_, _) => Record($"node {index}");
                models[i].PropertyChanged += (_, e) =>
                {
                    if (e.PropertyName == nameof(NodeViewModel.Location))
                        modelChanges.Add(index);
                };
            }

            for (int mode = 0; mode < Cases.Length; mode++)
                foreach (bool relative in new[] { false, true })
                    foreach (bool explicitContainers in new[] { false, true })
                    {
                        for (int i = 0; i < nodes.Length; i++)
                            models[i].Location = ToPoint(Origins[i]);
                        trace.Clear();
                        modelChanges.Clear();

                        var (name, selection, relativeTo) = Cases[mode];
                        var alignment = (Alignment)mode;
                        var expected = relative ? relativeTo : selection;
                        var changed = Enumerable.Range(0, 2).Where(i => expected[i] != Origins[i]).ToArray();
                        Require(alignment.ToString() == name, "Alignment enum differs from WPF.");
                        if (explicitContainers)
                            editor.AlignContainers(nodes.Take(2), alignment, relative ? nodes[2] : null);
                        else
                            editor.AlignSelection(alignment, relative ? nodes[2] : null);
                        editor.UpdateLayout();

                        Require(trace.SequenceEqual(changed.Select(i => ($"node {i}", true, true))
                            .Prepend(("start", true, false)).Append(("complete", false, false))),
                            $"{name}: drag commands and coordinate events differ from WPF.");
                        Require(modelChanges.SequenceEqual(changed) && moved == 0,
                            $"{name}: model notification count or ItemsMoved differs from WPF.");
                        for (int i = 0; i < nodes.Length; i++)
                        {
                            var location = ToPoint(i == 2 ? Origins[2] : expected[i]);
                            Require(nodes[i].Location == location && models[i].Location == location, $"{name}: node {i} has a different location.");
                            CheckPoint(nodes[i].TransformToVisual(editor).TransformPoint(default),
                                location.X * editor.ViewportZoom, location.Y * editor.ViewportZoom,
                                $"{name}: arranged graph location", tolerance: visualTolerance);
                        }
                    }

            var beforeDrag = nodes.Select(node => node.Location).ToArray();
            editor.BeginDragging();
            editor.AlignSelection(Alignment.Left);
            editor.AlignContainers(Enumerable.Range(0, 1).Select<int, ItemContainer>(_ => throw new InvalidOperationException()), Alignment.Top);
            Require(editor.IsDragging && beforeDrag.SequenceEqual(nodes.Select(node => node.Location)), "Alignment changed an active drag.");
            editor.CancelDragging();

            RejectAlignment<InvalidOperationException>(Array.Empty<ItemContainer>(), Alignment.Left);
            RejectAlignment<ArgumentOutOfRangeException>(nodes, (Alignment)99);
            editor.AlignContainers(Array.Empty<ItemContainer>(), Alignment.Left, nodes[2]);
            editor.AlignSelection(Alignment.Left, nodes[2]);
            Require(models[0].Location.X == Origins[2].X && models[1].Location.X == Origins[2].X && !nodes[1].IsDraggable,
                "A valid alignment after invalid input did not update both nodes.");
            Console.WriteLine("PASS WPF alignment for six modes and both entry points, bound locations, layout and drag lifecycle");

            void Record(string name) => trace.Add((name, editor.IsDragging, editor.IsBulkUpdatingItems));

            void RejectAlignment<TException>(IEnumerable<ItemContainer> containers, Alignment alignment) where TException : Exception
            {
                try
                {
                    editor.AlignContainers(containers, alignment);
                }
                catch (TException)
                {
                    Require(!editor.IsDragging && !editor.IsBulkUpdatingItems, "Rejected alignment left the editor busy.");
                    return;
                }
                throw new InvalidOperationException($"Expected {typeof(TException).Name}.");
            }
        }
        finally
        {
            Host.Children.Remove(editor);
        }
    }
}

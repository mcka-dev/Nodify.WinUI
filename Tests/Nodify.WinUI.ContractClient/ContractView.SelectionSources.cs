using System.Collections.ObjectModel;
using Microsoft.UI.Xaml;
using Nodify;
using Windows.Foundation;

namespace ContractClient;

public sealed partial class ContractView
{
    private async Task VerifyIndependentSelectionAsync()
    {
        var a = new NodeViewModel { Location = new Point(-10000, -7000) };
        var b = new NodeViewModel { Location = new Point(40000, 30000) };
        var graph = new ObservableCollection<NodeViewModel> { a, b };
        var leftSelection = new ObservableCollection<NodeViewModel> { a };
        var rightSelection = new ObservableCollection<NodeViewModel> { b };
        var left = new BoundNodeEditor { Width = 180, Height = 100, ItemsSource = graph, SelectedItems = leftSelection };
        var right = new BoundNodeEditor { Width = 180, Height = 100, ItemsSource = graph, SelectedItems = rightSelection };
        Host.Children.Add(left);
        Host.Children.Add(right);
        try
        {
            await WaitForAsync(() => left.ContainerFromItem(a) is ItemContainer && right.ContainerFromItem(b) is ItemContainer,
                "Materializing independent graph views");
            var leftA = (ItemContainer)left.ContainerFromItem(a);
            var rightA = (ItemContainer)right.ContainerFromItem(a);
            var rightB = (ItemContainer)right.ContainerFromItem(b);
            Require(leftA.IsSelected && !rightA.IsSelected && rightB.IsSelected, "Two editors shared selection state.");
            leftA.Width = leftA.Height = 10;
            left.UpdateLayout();
            left.InvertSelection(new Rect(-10001, -7001, 12, 12), fit: true);
            Require(leftSelection.Count == 0 && rightSelection.Count == 1 && rightB.IsSelected,
                "Negative coordinates or independent selection failed.");
            leftA.Select(SelectionType.Append);
            graph.Remove(a);
            await WaitForAsync(() => left.ContainerFromItem(a) == null && leftSelection.Count == 0 && left.SelectedContainersCount == 0,
                "Removing a selected model from a shared graph");
            graph.Add(a);
            await WaitForAsync(() => left.ContainerFromItem(a) is ItemContainer, "Recreating a removed node");
            Require(!((ItemContainer)left.ContainerFromItem(a)).IsSelected && rightB.IsSelected && rightSelection.Count == 1,
                "A recreated container inherited stale selection.");
            Console.WriteLine("PASS independent selections, negative graph coordinates and removal/recreation of a selected model");
        }
        finally
        {
            Host.Children.Remove(left);
            Host.Children.Remove(right);
        }
    }
}

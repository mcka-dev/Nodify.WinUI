using Nodify.ContractTests;
using Xunit;
using static Nodify.ContractTests.AlignmentScenario;

namespace Nodify.Wpf.ContractTests;

public sealed class AlignmentContractTests
{
    public static TheoryData<int, bool, bool> Modes
    {
        get
        {
            TheoryData<int, bool, bool> result = new();
            for (int i = 0; i < Cases.Length; i++)
                foreach (bool relative in new[] { false, true })
                    foreach (bool explicitContainers in new[] { false, true })
                        result.Add(i, relative, explicitContainers);
            return result;
        }
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public Task AlignsInGraphSpaceAndNotifiesModels(int mode, bool relative, bool explicitContainers) => StaThread.Run(() =>
    {
        var (editor, models, nodes) = CreateScene();
        var (name, selection, relativeTo) = Cases[mode];
        var alignment = (Alignment)mode;
        Assert.Equal(name, alignment.ToString());
        var expected = relative ? relativeTo : selection;
        var changed = Enumerable.Range(0, 2).Where(i => expected[i] != Origins[i]).ToArray();
        var trace = new List<string>();
        var modelChanges = new List<int>();
        editor.ItemsMoved += (_, _) => trace.Add("items moved");
        editor.ItemsDragStartedCommand = new RecordingCommand(_ => true, _ =>
        {
            Assert.True(editor.IsDragging);
            Assert.False(editor.IsBulkUpdatingItems);
            trace.Add("start");
        });
        editor.ItemsDragCompletedCommand = new RecordingCommand(_ => true, _ =>
        {
            Assert.False(editor.IsDragging);
            Assert.False(editor.IsBulkUpdatingItems);
            trace.Add("complete");
        });
        for (int i = 0; i < nodes.Length; i++)
        {
            int index = i;
            nodes[i].LocationChanged += (_, _) =>
            {
                Assert.True(editor.IsDragging);
                Assert.True(editor.IsBulkUpdatingItems);
                trace.Add($"node {index}");
            };
            models[i].PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(GraphNode.Location))
                    modelChanges.Add(index);
            };
        }

        if (explicitContainers)
            editor.AlignContainers(nodes.Take(2), alignment, relative ? nodes[2] : null);
        else
            editor.AlignSelection(alignment, relative ? nodes[2] : null);

        Assert.Equal(expected.Append(Origins[2]).Select(p => p.ToWpfPoint()), nodes.Select(node => node.Location));
        Assert.Equal(nodes.Select(node => node.Location), models.Select(model => model.Location));
        Assert.Equal(changed, modelChanges);
        Assert.Equal(changed.Select(i => $"node {i}").Prepend("start").Append("complete"), trace);
        Assert.False(nodes[1].IsDraggable);
    });

    [Fact]
    public Task AlignDoesNotEnumerateContainersWhileDragging() => StaThread.Run(() =>
    {
        var (editor, _, nodes) = CreateScene();
        editor.BeginDragging();
        editor.AlignSelection(Alignment.Left);
        editor.AlignContainers(Enumerable.Range(0, 1).Select<int, ItemContainer>(_ => throw new InvalidOperationException()), Alignment.Top);
        Assert.Equal(Origins.Select(p => p.ToWpfPoint()), nodes.Select(n => n.Location));
        Assert.True(editor.IsDragging);
        editor.CancelDragging();
    });

    [Fact]
    public Task AlignmentReportsInvalidModeAndMissingReferenceForEmptyCollection() => StaThread.Run(() =>
    {
        var (empty, _, _) = CreateScene();
        Assert.Throws<InvalidOperationException>(() => empty.AlignContainers(Array.Empty<ItemContainer>(), Alignment.Left));
        var (invalid, _, nodes) = CreateScene();
        Assert.Throws<ArgumentOutOfRangeException>(() => invalid.AlignContainers(nodes, (Alignment)99));
        var (withReference, _, referenceNodes) = CreateScene();
        withReference.AlignContainers(Array.Empty<ItemContainer>(), Alignment.Left, referenceNodes[2]);
        Assert.False(withReference.IsDragging);
        Assert.False(withReference.IsBulkUpdatingItems);
    });

    private static (NodifyEditor Editor, GraphNode[] Models, ItemContainer[] Nodes) CreateScene()
    {
        var scene = new ItemInteractionScene();
        for (int i = 0; i < Origins.Length; i++)
        {
            scene.Nodes[i].Location = Origins[i].ToWpfPoint();
            scene.Containers[i].Width = Sizes[i].Width;
            scene.Containers[i].Height = Sizes[i].Height;
        }
        scene.Containers[1].IsDraggable = false;
        scene.Selection.Add(scene.Nodes[0]);
        scene.Selection.Add(scene.Nodes[1]);
        scene.Editor.UpdateLayout();
        return (scene.Editor, scene.Nodes, scene.Containers);
    }
}

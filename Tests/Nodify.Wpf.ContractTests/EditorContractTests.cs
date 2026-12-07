using System.Windows;
using System.Windows.Data;
using System.Windows.Input;
using Nodify.ContractTests;
using Nodify.Interactivity;
using Windows.Win32;
using Xunit;
using MouseGesture = Nodify.Interactivity.MouseGesture;

namespace Nodify.Wpf.ContractTests;

public sealed class EditorContractTests
{
    [Fact]
    public Task GeneratedContainerSynchronizesLocationInBothDirections() => StaThread.Run(() =>
    {
        var scene = new EditorScene();
        Assert.Same(scene.Node, scene.Container.DataContext);
        Assert.Equal(new Point(), scene.Container.Location);

        scene.Node.Location = ContractScenario.ModelLocation.ToWpfPoint();
        Assert.Equal(scene.Node.Location, scene.Container.Location);
        scene.Container.Location = ContractScenario.EditedLocation.ToWpfPoint();
        Assert.Equal(ContractScenario.EditedLocation.ToWpfPoint(), scene.Node.Location);
        Assert.True(BindingOperations.IsDataBound(scene.Container, ItemContainer.LocationProperty));

        scene.Node.Location = new Point(-12, 4);
        Assert.Equal(new Point(-12, 4), scene.Container.Location);
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task LocationChangedBubblesWithTheOriginalContainer(bool handleAtEditor) => StaThread.Run(() =>
    {
        var scene = new EditorScene();
        var trace = new List<string>();
        RoutedEventArgs? first = null;
        scene.Container.LocationChanged += (sender, args) =>
        {
            Assert.Same(scene.Container, sender);
            Assert.Same(scene.Container, args.Source);
            Assert.Same(scene.Container, args.OriginalSource);
            first = args;
            trace.Add("container");
        };
        scene.Editor.AddHandler(ItemContainer.LocationChangedEvent, new RoutedEventHandler((sender, args) =>
        {
            Assert.Same(scene.Editor, sender);
            Assert.Same(first, args);
            trace.Add("editor");
            args.Handled = handleAtEditor;
        }));
        scene.Root.AddHandler(ItemContainer.LocationChangedEvent,
            new RoutedEventHandler((_, _) => trace.Add("ordinary ancestor")));
        scene.Root.AddHandler(ItemContainer.LocationChangedEvent, new RoutedEventHandler((sender, args) =>
        {
            Assert.Same(scene.Root, sender);
            Assert.Same(first, args);
            Assert.Same(scene.Container, args.OriginalSource);
            Assert.Equal(handleAtEditor, args.Handled);
            trace.Add("observing ancestor");
        }), handledEventsToo: true);

        scene.Node.Location = ContractScenario.ModelLocation.ToWpfPoint();
        scene.Container.Location = scene.Node.Location;
        string[] expected = handleAtEditor
            ? ["container", "editor", "observing ancestor"]
            : ["container", "editor", "ordinary ancestor", "observing ancestor"];
        Assert.Equal(expected, trace);
    });

    [Fact]
    public Task LiveContainerUsesRemappedReplaceGesture() => StaThread.Run(() =>
    {
        var scene = new EditorScene();
        var gestures = new EditorGestures();
        scene.Editor.InputGestures = gestures;
        var replace = scene.Container.ActualGestures.ItemContainer.Selection.Replace;
        Assert.NotSame(replace, EditorGestures.Mappings.ItemContainer.Selection.Replace);

        // WPF queries the calling thread's keyboard state even for a synthetic routed mouse event.
        // SetKeyboardState is local to this STA's input queue and does not inject system-wide input.
        var savedKeys = new byte[256];
        Assert.True(PInvoke.GetKeyboardState(savedKeys));
        try
        {
            var keys = new byte[256];
            Assert.True(PInvoke.SetKeyboardState(keys));
            Assert.True(replace.Matches(scene.Container, Button(Mouse.MouseDownEvent, MouseButton.Left)));
            replace.Value = new MouseGesture(MouseAction.RightClick, ModifierKeys.Control);
            Assert.False(replace.Matches(scene.Container, Button(Mouse.MouseDownEvent, MouseButton.Left)));
            Assert.False(replace.Matches(scene.Container, Button(Mouse.MouseDownEvent, MouseButton.Right)));

            keys[KeyInterop.VirtualKeyFromKey(Key.LeftCtrl)] = 0x80;
            const int virtualKeyControl = 0x11;
            keys[virtualKeyControl] = 0x80;
            Assert.True(PInvoke.SetKeyboardState(keys));
            var down = Button(Mouse.MouseDownEvent, MouseButton.Right);
            Assert.True(replace.Matches(scene.Container, down));
            scene.Container.RaiseEvent(down);
            scene.Container.RaiseEvent(Button(Mouse.MouseUpEvent, MouseButton.Right));
            Assert.Same(scene.Node, scene.Editor.SelectedItem);

            replace.Unbind();
            Assert.False(replace.Matches(scene.Container, Button(Mouse.MouseDownEvent, MouseButton.Right)));
        }
        finally
        {
            Assert.True(PInvoke.SetKeyboardState(savedKeys));
        }
    });

    private static MouseButtonEventArgs Button(RoutedEvent routedEvent, MouseButton button)
        => new(Mouse.PrimaryDevice, Environment.TickCount, button) { RoutedEvent = routedEvent };

    [Theory]
    [Trait("Baseline", "Checkout")]
    [InlineData(-10.01, -20)]
    [InlineData(-10, -10)]
    [InlineData(-0.01, -10)]
    [InlineData(0, 0)]
    [InlineData(9.99, 0)]
    [InlineData(10, 10)]
    public Task SnapRoundsTowardNegativeInfinity(double input, double expected) => StaThread.Run(() =>
    {
        var editor = new NodifyEditor { GridCellSize = 10 };
        Assert.Equal(expected, editor.SnapToGrid(input));
    });
}

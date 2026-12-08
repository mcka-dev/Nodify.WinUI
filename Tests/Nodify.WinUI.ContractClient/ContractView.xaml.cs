using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using GridPath = Microsoft.UI.Xaml.Shapes.Path;
using ItemContainer = Nodify.ItemContainer;
using Nodify.ContractTests;
using Nodify.Events;
using Nodify.Interactivity;
using Windows.Foundation;
using Windows.Storage.Streams;
using Windows.System;

namespace ContractClient;

public sealed partial class ContractView : UserControl
{
    private readonly NodeViewModel _model = new();

    public ContractView()
    {
        InitializeComponent();
        DataContext = _model;
    }

    internal async Task VerifyAsync(Window window, bool nativeInput)
    {
        var editorReferences = typeof(Nodify.NodifyEditor).Assembly.GetReferencedAssemblies();
        Require(!editorReferences.Any(reference => reference.Name is "PresentationFramework" or "PresentationCore" or "WindowsBase" or "System.Xaml" or "System.Windows.Forms"),
            "The WinUI library references the legacy desktop UI stack.");
        var target = ToPoint(ContractScenario.ModelLocation);
        var edited = ToPoint(ContractScenario.EditedLocation);
        var route = new List<(string Listener, object Sender, LocationChangedEventArgs Args)>();
        bool handleAtEditor = false;
        Item.LocationChanged += (sender, args) => route.Add(("item", sender!, args));
        ItemContainer.AddLocationChangedHandler(Editor, (sender, args) =>
        {
            route.Add(("editor", sender!, args));
            args.Handled = handleAtEditor;
        });
        ItemContainer.AddLocationChangedHandler(Host, (sender, args) => route.Add(("outer", sender!, args)));
        ItemContainer.AddLocationChangedHandler(Host, (sender, args) => route.Add(("observer", sender!, args)), true);

        _model.Location = target;
        await WaitForAsync(() => Item.Location == target, "Location from the view model");
        VerifyRoute(["item", "editor", "outer", "observer"], default, target);
        Console.WriteLine("PASS VM -> Location, item -> editor -> ancestor");

        route.Clear();
        handleAtEditor = true;
        Item.Location = edited;
        await WaitForAsync(() => _model.Location == edited, "Location to the view model");
        VerifyRoute(["item", "editor", "observer"], target, edited);

        route.Clear();
        Item.Location = edited;
        Require(route.Count == 0, "Assigning the current value raised an event.");
        _model.Location = target;
        await WaitForAsync(() => Item.Location == target, "TwoWay binding after editing");
        _model.Location = edited;
        await WaitForAsync(() => Item.Location == edited, "Restore visible node position");
        Console.WriteLine("PASS Location -> VM, handled route, preserved binding");

        await VerifyConnectionAsync();
        await VerifyConnectionGeometryAsync();
        await VerifyConnectionLayerAsync(window, nativeInput);
        await VerifyPendingConnectionsAsync(window, nativeInput);
        await VerifyCuttingAsync(window, nativeInput);
        await VerifyItemsSourceAsync();
        await VerifyInsetViewportAsync();
        await VerifyScrollBindingsAsync();
        await VerifyTemplatePartsAsync();
        await VerifyMinimapAsync(window, nativeInput);
        await VerifyThemesAsync();
        await VerifyNavigationAndAutomationAsync(window, nativeInput);
        await VerifyAlignmentAsync();
        await VerifyPushAsync(window, nativeInput);
        await VerifyGroupingAsync(window, nativeInput);
        await VerifyGroupingResizeAsync(window, nativeInput);
        await VerifyConnectorsAsync();
        await VerifyDecoratorsAsync(window, nativeInput);
        await VerifyNodeViewsAsync(window, nativeInput);
        await VerifyItemInteractionsAsync(window, nativeInput);
        await VerifyInputProcessorAsync(window, nativeInput);
        if (nativeInput)
            await VerifyDragGesturesAsync(window);
        await VerifyViewportAsync(window, nativeInput);
        if (nativeInput)
            await VerifyGesturesAsync(window);

        void VerifyRoute(string[] expected, Point oldValue, Point newValue)
        {
            var actual = route.Select(entry => entry.Listener);
            Require(actual.SequenceEqual(expected), $"Event route: {string.Join(", ", actual)}.");
            foreach (var (listener, sender, args) in route)
            {
                var expectedSender = listener switch { "item" => (object)Item, "editor" => Editor, _ => Host };
                Require(ReferenceEquals(expectedSender, sender), $"Unexpected sender at {listener}.");
                Require(ReferenceEquals(args.OriginalSource, Item), $"Unexpected original source at {listener}.");
                Require(args.OldLocation == oldValue && args.NewLocation == newValue, $"Unexpected location at {listener}.");
            }
        }
    }

    private async Task VerifyItemsSourceAsync()
    {
        var first = new NodeViewModel { Location = ToPoint(ContractScenario.ModelLocation) };
        var second = new NodeViewModel { Location = ToPoint(ContractScenario.EditedLocation) };
        foreach (var model in new[] { first, second })
        {
            BoundEditor.ItemsSource = new[] { model };
            BoundEditor.UpdateLayout();
            await WaitForAsync(() => BoundEditor.ContainerFromItem(model) is ItemContainer item && item.Location == model.Location,
                "Binding on the generated container");
            var container = (ItemContainer)BoundEditor.ContainerFromItem(model);
            container.Location = new Point(32, 16);
            Require(model.Location == container.Location, "Editing a generated container did not update its model.");
        }
        first.Location = default;
        Require(((ItemContainer)BoundEditor.ContainerFromItem(second)).Location == second.Location, "A removed model changed the new container.");
        Console.WriteLine("PASS ItemsSource, generated container and source replacement");
    }

    private static async Task VerifyInitialGridRenderingAsync(FrameworkElement view)
    {
        var bitmap = new RenderTargetBitmap();
        foreach (var name in new[] { "FineGrid", "CoarseGrid" })
        {
            var path = FindVisual<GridPath>(view, candidate => candidate.Name == name);
            Require(path.Data is GeometryGroup { Children.Count: > 1 }, $"{name} has no initial grid geometry.");

            var gridColor = path.ActualTheme == ElementTheme.Light ? Windows.UI.Color.FromArgb(255, 126, 180, 234)
                : Windows.UI.Color.FromArgb(255, 51, 51, 55);
            if (!new Windows.UI.ViewManagement.AccessibilitySettings().HighContrast)
                Require(path.Stroke is SolidColorBrush brush && brush.Color == gridColor, $"{name} must use the WPF grid brush.");
            await bitmap.RenderAsync(path);
            using var reader = DataReader.FromBuffer(await bitmap.GetPixelsAsync());
            var pixels = new byte[reader.UnconsumedBufferLength];
            reader.ReadBytes(pixels);
            Require(HasVisibleStroke(pixels), $"{name} must render before any viewport interaction. " +
                $"Path={path.ActualSize}, geometry={path.Data.Bounds}, stroke={path.StrokeThickness}, bitmap={bitmap.PixelWidth}×{bitmap.PixelHeight}.");
        }

        Console.WriteLine("PASS fine and coarse grids render before viewport interaction");

        static bool HasVisibleStroke(byte[] pixels)
        {
            for (int index = 3; index < pixels.Length; index += 4)
            {
                if (pixels[index] >= 8)
                    return true;
            }
            return false;
        }
    }

    private async Task VerifyConnectionAsync()
    {
        Require(Curve.Source == ToPoint(ContractScenario.CurveStart) && Curve.Target == ToPoint(ContractScenario.CurveEnd),
            "The XAML connection endpoints did not match the WPF scenario.");
        var bitmap = new RenderTargetBitmap();
        await bitmap.RenderAsync(CurveSurface);
        using var reader = DataReader.FromBuffer(await bitmap.GetPixelsAsync());
        var pixels = new byte[reader.UnconsumedBufferLength];
        reader.ReadBytes(pixels);
        Require(bitmap.PixelWidth > 0 && bitmap.PixelHeight > 0, "Empty connection bitmap.");
        Require(IsStroke(ContractScenario.CurveOnStroke), "The displayed custom Bezier curve missed its midpoint.");
        Require(!IsStroke(ContractScenario.CurveOffStroke), "The connection rendered a straight chord.");
        Console.WriteLine("PASS custom cubic stroke filled (60, 60), clear at (60, 0)");

        bool IsStroke((double X, double Y) sample)
        {
            int x = (int)Math.Round(sample.X * bitmap.PixelWidth / Curve.ActualWidth);
            int y = (int)Math.Round(sample.Y * bitmap.PixelHeight / Curve.ActualHeight);
            int index = (y * bitmap.PixelWidth + x) * 4;
            return pixels[index + 3] > 127 && pixels[index] < 64 && pixels[index + 1] < 64 && pixels[index + 2] < 64;
        }
    }

    private async Task VerifyGesturesAsync(Window window)
    {
        Editor.InputGestures = new EditorGestures();
        int releases = 0;
        Editor.AddHandler(UIElement.PointerReleasedEvent, new PointerEventHandler((_, _) => releases++), true);
        await ClickAsync(false, false);
        Require(Item.IsSelected, "The default left-click gesture did not select the item.");
        Item.IsSelected = false;
        Editor.ActualGestures.ItemContainer.Selection.Replace.Value =
            new MouseGesture(PointerUpdateKind.RightButtonPressed, VirtualKeyModifiers.Control);
        await ClickAsync(false, false);
        Require(!Item.IsSelected, "The old gesture still selected the item.");
        await ClickAsync(true, false);
        Require(!Item.IsSelected, "Right click without Ctrl selected the item.");
        await ClickAsync(true, true);
        Require(Item.IsSelected, "Ctrl+right click did not select the item.");
        Editor.ActualGestures.ItemContainer.Selection.Replace.Unbind();
        Item.IsSelected = false;
        await ClickAsync(true, true);
        Require(!Item.IsSelected, "An unbound gesture still selected the item.");
        Console.WriteLine("PASS native input: default, rejected old gesture, remapped gesture");

        async Task ClickAsync(bool rightButton, bool control)
        {
            var position = NativePointer.ToScreen(window, Item, new Point(Item.ActualWidth / 2, Item.ActualHeight / 2));
            int count = releases;
            await NativePointer.ClickAsync(window, position, rightButton, control, () => releases > count);
        }
    }

    internal static async Task WaitForAsync(Func<bool> ready, string operation)
    {
        var timeout = System.Diagnostics.Stopwatch.StartNew();
        while (!ready())
        {
            if (timeout.Elapsed > TimeSpan.FromSeconds(5))
                throw new TimeoutException(operation);
            await Task.Delay(20);
        }
    }

    private static Point ToPoint((double X, double Y) point) => new(point.X, point.Y);

    internal static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}

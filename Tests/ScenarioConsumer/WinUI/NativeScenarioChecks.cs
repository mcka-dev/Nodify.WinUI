using System.Collections.ObjectModel;
using ContractClient;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Nodify.Interactivity;
using Windows.Foundation;
using Windows.Win32.UI.Input.KeyboardAndMouse;
using ItemContainer = Nodify.ItemContainer;
using static ScenarioConsumer.ScenarioCases;

namespace ScenarioConsumer.WinUI;

internal static class NativeScenarioChecks
{
    internal static async Task RunAsync(Window window, ScenarioView view, ObservableCollection<ScenarioCard> cards)
    {
        var editor = view.Editor;
        editor.ViewportZoom = 1;
        editor.ViewportLocation = default;
        var first = (ItemContainer)editor.ContainerFromItem(cards[0]);
        var second = (ItemContainer)editor.ContainerFromItem(cards[1]);
        await ScenarioCheck.Ready(() =>
            ScenarioCheck.Find<ScenarioConnector>(first, "CardPort") is { ActualWidth: > 0, Container: not null },
            "Load the custom card and connector templates");
        Require(ScenarioCheck.Find<TextBlock>(first, "CardTitle")?.Text == cards[0].Name,
            "The card template did not show the bound model");
        var port = ScenarioCheck.Find<ScenarioConnector>(first, "CardPort")!;
        var anchorElement = ScenarioCheck.Find<Border>(port, "PART_Connector");
        Require(anchorElement is { ActualWidth: 12, ActualHeight: 12 } && ReferenceEquals(port.AnchorElement, anchorElement),
            "The derived connector did not use the custom anchor part");
        port.UpdateAnchor();
        var originalAnchor = port.Anchor;
        var originalLocation = cards[0].Location;
        cards[0].Location = new Point(originalLocation.X + 10, originalLocation.Y + 5);
        await ScenarioCheck.Ready(() => Near(port.Anchor, new Point(originalAnchor.X + 10, originalAnchor.Y + 5)),
            "Update the derived connector anchor when the card moves");
        cards[0].Location = originalLocation;
        Console.WriteLine("PASS package card data template, custom connector part and bound anchor updates");

        var start = new Point(editor.ActualWidth * 0.55, editor.ActualHeight * 0.82);
        var end = new Point(start.X + 60, start.Y - 20);
        var screenStart = NativePointer.ToScreen(window, editor, start);
        var screenEnd = NativePointer.ToScreen(window, editor, end);
        var anchor = editor.GetLocationInsideEditor(start, editor);
        double expectedZoom = Math.Pow(2, 1d / 3);
        await NativePointer.WheelAsync(window, screenStart, () => Math.Abs(editor.ViewportZoom - expectedZoom) < 0.00001,
            control: true);
        Require(Near(editor.GetLocationInsideEditor(start, editor), anchor), "Ctrl+wheel did not hold the pointer anchor");
        Console.WriteLine("PASS native Ctrl+wheel zoom and pointer anchor");

        editor.ViewportZoom = 1;
        editor.ViewportLocation = default;
        editor.Select(first);
        var pointerEvents = new List<string>();
        PointerEventHandler trace = (_, args) =>
        {
            var point = args.GetCurrentPoint(editor);
            pointerEvents.Add($"{point.Properties.PointerUpdateKind}: {point.Position} {args.KeyModifiers} {args.OriginalSource?.GetType().Name} viewport={editor.ViewportLocation} panning={editor.IsPanning}");
        };
        editor.AddHandler(UIElement.PointerPressedEvent, trace, true);
        editor.AddHandler(UIElement.PointerMovedEvent, trace, true);
        editor.AddHandler(UIElement.PointerReleasedEvent, trace, true);
        try
        {
            await NativePointer.DragAsync(window, screenStart, screenEnd, middleButton: false,
                captured: () => editor.IsPanning && editor.PointerCaptures is { Count: > 0 },
                moved: () => editor.ViewportLocation.X < -40 && editor.ViewportLocation.Y > 10,
                settleCursor: true, control: true);
            await ScenarioCheck.Ready(() => !editor.IsPanning && editor.PointerCaptures is not { Count: > 0 },
                "Finish panning and release the pointer");
        }
        catch (TimeoutException)
        {
            Console.Error.WriteLine($"Ctrl+drag from {start} ({screenStart}) to {end} ({screenEnd}), scale {editor.XamlRoot.RasterizationScale}:");
            Console.Error.WriteLine(string.Join(Environment.NewLine, pointerEvents));
            throw;
        }
        finally
        {
            editor.RemoveHandler(UIElement.PointerPressedEvent, trace);
            editor.RemoveHandler(UIElement.PointerMovedEvent, trace);
            editor.RemoveHandler(UIElement.PointerReleasedEvent, trace);
        }
        Require(editor.SelectedCard == cards[0] && cards[0].Location == originalLocation,
            "Ctrl+drag must pan the viewport, release capture and keep the selected card at its location");
        Console.WriteLine("PASS native Ctrl+left drag pans, releases capture and preserves selection");

        editor.ViewportLocation = default;
        editor.ActivateNavigationLayer(KeyboardNavigationLayerId.Nodes);
        editor.Select(first);
        Require(editor.Focus(FocusState.Programmatic), "Could not focus the editor before pressing Right");
        await NativePointer.PressKeyAsync(window, screenStart, VIRTUAL_KEY.VK_RIGHT, null, () =>
            editor.SelectedCard == cards[1] && ReferenceEquals(FocusManager.GetFocusedElement(editor.XamlRoot), second),
            "The Right key must move focus and selection to the next card");
        Console.WriteLine("PASS native Right key moves focus and selection");
    }

    private static bool Near(Point actual, Point expected) =>
        Math.Abs(actual.X - expected.X) < 1 && Math.Abs(actual.Y - expected.Y) < 1;
}

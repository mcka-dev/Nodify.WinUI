using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Shapes;
using Nodify;
using Nodify.Events;
using Nodify.Interactivity;
using Windows.Foundation;
using Windows.Win32.UI.Input.KeyboardAndMouse;
using ItemContainer = Nodify.ItemContainer;
using static Nodify.ContractTests.PushScenario;

namespace ContractClient;

public sealed partial class ContractView
{
    private async Task VerifyPushAsync(Window window, bool nativeInput)
    {
        var models = Origins.Select(location => new NodeViewModel { Location = ToPoint(location) }).ToArray();
        var editor = new BoundNodeEditor
        {
            Width = 240,
            Height = 160,
            Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Transparent),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            ViewportZoom = 2,
            GridCellSize = GridSize,
            ItemsSource = models,
            InputGestures = new EditorGestures(),
            DisableAutoPanning = true
        };
        bool originalPushCancellation = NodifyEditor.AllowPushItemsCancellation;
        bool originalDragCancellation = NodifyEditor.AllowDraggingCancellation;
        bool originalToggle = EditorState.EnableToggledPushingItemsMode;
        Host.Children.Add(editor);
        try
        {
            await WaitForAsync(() => editor.IsLoaded && editor.ContainerFromIndex(3) is ItemContainer, "Push scene layout");
            var nodes = models.Select(model => (ItemContainer)editor.ContainerFromItem(model)).ToArray();
            foreach (var node in nodes)
                node.Height = node.Width = 12;
            nodes[2].IsDraggable = false;
            editor.UpdateLayout();
            var stripe = FindVisual<Rectangle>(editor, candidate => candidate.Name == "PART_PushedArea");
            var moves = new List<(ItemsMovedEventArgs Args, bool Pushing, bool Dragging)>();
            editor.ItemsMoved += (_, args) => moves.Add((args, editor.IsPushingItems, editor.IsDragging));

            foreach (bool horizontal in new[] { true, false })
                foreach (var (cancel, allowPushCancellation, allowDragCancellation) in new[]
                {
                    (false, true, true), (true, true, true), (true, false, true), (true, true, false)
                })
                {
                    ResetScene();
                    NodifyEditor.AllowPushItemsCancellation = allowPushCancellation;
                    NodifyEditor.AllowDraggingCancellation = allowDragCancellation;
                    var orientation = horizontal ? Orientation.Horizontal : Orientation.Vertical;
                    editor.BeginPushingItems(ToPoint(Start), orientation);
                    Require(editor.IsDragging && editor.IsPushingItems && editor.PushedAreaOrientation == orientation, "Push did not acquire the drag transaction.");
                    editor.BeginPushingItems(new Point(-100, -100), horizontal ? Orientation.Vertical : Orientation.Horizontal);
                    CheckStripe(horizontal ? new Rect(10, -100, 0, 280) : new Rect(-100, 20, 320, 0));
                    editor.UpdatePushedArea(ToPoint(Updates[0]));
                    CheckStripe(horizontal ? new Rect(10, -100, 10, 280) : new Rect(-100, 20, 320, 20));
                    editor.UpdatePushedArea(ToPoint(Updates[1]));
                    CheckStripe(horizontal ? new Rect(-10, -100, 2, 280) : new Rect(-100, -10, 320, 2));
                    editor.ViewportLocation = ToPoint(ViewportAfterPan);
                    CheckStripe(horizontal ? new Rect(-10, -75, 2, 280) : new Rect(-130, -10, 320, 2));
                    editor.UpdatePushedArea(ToPoint(Updates[2]));
                    CheckStripe(horizontal ? new Rect(10, -75, 20, 280) : new Rect(-130, 20, 320, 30));
                    Require(models.Select(model => model.Location).SequenceEqual(Origins.Select(ToPoint)), "Push preview changed the bound locations.");
                    if (cancel)
                        editor.CancelPushingItems();
                    else
                        editor.EndPushingItems();
                    CheckFinished(horizontal, !cancel || !allowPushCancellation || !allowDragCancellation);
                }

            ResetScene();
            editor.BeginDragging(nodes.Take(1));
            editor.BeginPushingItems(ToPoint(Start), Orientation.Horizontal);
            Require(editor.IsDragging && !editor.IsPushingItems, "Push replaced a pre-existing drag operation.");
            editor.EndPushingItems();
            Require(editor.IsDragging, "Ending an idle push ended an unrelated drag.");
            editor.CancelDragging();
            Console.WriteLine("PASS WPF push in two directions, boundary and locked nodes, grid reversal, viewport and cancellation flags");
            if (!nativeInput)
                return;

            NodifyEditor.AllowPushItemsCancellation = true;
            NodifyEditor.AllowDraggingCancellation = true;
            await CheckNativePushAsync(horizontal: true, cancel: false);
            await CheckNativePushAsync(horizontal: false, cancel: true);
            NodifyEditor.AllowPushItemsCancellation = false;
            await CheckNativePushAsync(horizontal: false, cancel: true);
            Console.WriteLine("PASS native Ctrl+Shift push, modifier release before button-up, Escape cancellation and disabled cancellation");

            ResetScene();
            NodifyEditor.AllowPushItemsCancellation = true;
            editor.AutoPanSpeed = 4;
            editor.DisableAutoPanning = false;
            var edgeStart = NativePointer.ToScreen(window, editor, new Point(16, 36));
            var edgeThreshold = NativePointer.ToScreen(window, editor, new Point(44, 36));
            var edge = NativePointer.ToScreen(window, editor, new Point(236, 36));
            await NativePointer.PushAsync(window, edgeStart, edgeThreshold, edge, Captured, () => editor.IsPushingItems,
                () => editor.PushedArea.Width > 70, async () =>
                {
                    var origin = editor.ViewportLocation;
                    double width = editor.PushedArea.Width;
                    await WaitForAsync(() => editor.ViewportLocation.X >= origin.X + 2 && editor.PushedArea.Width > width,
                        "Continue pushing while the pointer is stationary at the edge");
                    await NativePointer.PressKeyAsync(window, edge, VIRTUAL_KEY.VK_ESCAPE, null,
                        () => !editor.IsPushingItems, "Cancel push while auto-panning");
                });
            CheckFinished(horizontal: true, committed: false);
            var stopped = editor.ViewportLocation;
            await Task.Delay(60);
            Require(editor.ViewportLocation == stopped && !Captured(), "Cancelling push left auto-pan or capture active.");
            editor.DisableAutoPanning = true;
            Console.WriteLine("PASS native push auto-scroll follows a stationary pointer and stops on Escape");

            ResetScene();
            editor.ActualGestures.Editor.Pan.Unbind();
            editor.ActualGestures.Editor.PushItems.Value = new MouseGesture(PointerUpdateKind.MiddleButtonPressed);
            EditorState.EnableToggledPushingItemsMode = true;
            var start = NativePointer.ToScreen(window, editor, new Point(16, 36));
            var end = NativePointer.ToScreen(window, editor, new Point(64, 36));
            int releases = 0;
            Microsoft.UI.Xaml.Input.PointerEventHandler onRelease = (_, _) => releases++;
            editor.AddHandler(UIElement.PointerReleasedEvent, onRelease, true);
            try
            {
                await NativePointer.TogglePanAsync(window, start, end,
                    () => WaitForAsync(() => releases == 1, "Release the first click for toggle push"),
                    () => WaitForAsync(() => editor.IsPushingItems && editor.PushedAreaOrientation == Orientation.Horizontal,
                        "Start toggle push after crossing the threshold without buttons"),
                    () => WaitForAsync(() => releases == 2 && !editor.IsPushingItems && !Captured(), "End toggle push on the second click"));
                Require(moves.Count == 1 && stripe.Visibility == Visibility.Collapsed, "Toggle push did not finish its move.");
            }
            finally
            {
                editor.RemoveHandler(UIElement.PointerReleasedEvent, onRelease);
            }
            Console.WriteLine("PASS remapped toggle push starts after first release and stops after the second click");

            async Task CheckNativePushAsync(bool horizontal, bool cancel)
            {
                ResetScene();
                // Leave room for pointer rounding before the first eligible node's exact boundary.
                var from = NativePointer.ToScreen(window, editor, new Point(16, 36));
                var threshold = NativePointer.ToScreen(window, editor, horizontal ? new Point(44, 36) : new Point(16, 64));
                var drop = NativePointer.ToScreen(window, editor, horizontal ? new Point(64, 36) : new Point(16, 108));
                var orientation = horizontal ? Orientation.Horizontal : Orientation.Vertical;
                await NativePointer.PushAsync(window, from, threshold, drop, Captured,
                    () => editor.IsPushingItems && editor.PushedAreaOrientation == orientation,
                    () => horizontal ? editor.PushedArea.Width >= 20 : editor.PushedArea.Height >= 30,
                    cancel ? async () =>
                    {
                        bool keyUp = false;
                        Microsoft.UI.Xaml.Input.KeyEventHandler released = (_, e) => keyUp |= e.OriginalKey == Windows.System.VirtualKey.Escape;
                        editor.AddHandler(UIElement.KeyUpEvent, released, true);
                        try
                        {
                            await NativePointer.PressKeyAsync(window, drop, VIRTUAL_KEY.VK_ESCAPE, null,
                                () => keyUp, "Deliver Escape to the captured push");
                            Require(editor.IsPushingItems != NodifyEditor.AllowPushItemsCancellation, "Escape did not honor push cancellation.");
                        }
                        finally
                        {
                            editor.RemoveHandler(UIElement.KeyUpEvent, released);
                        }
                    } : null);
                await WaitForAsync(() => !editor.IsPushingItems && !Captured(), "Complete native push and clear its capture");
                CheckFinished(horizontal, !cancel || !NodifyEditor.AllowPushItemsCancellation);
            }

            void ResetScene()
            {
                editor.ViewportLocation = default;
                for (int i = 0; i < models.Length; i++)
                    models[i].Location = ToPoint(Origins[i]);
                editor.UpdateLayout();
                moves.Clear();
            }

            bool Captured() => editor.PointerCaptures is { Count: > 0 };

            void CheckStripe(Rect expected)
            {
                Require(editor.PushedArea == expected, $"Push area expected {expected}, got {editor.PushedArea}.");
                var location = editor.ViewportTransform.TransformPoint(new Point(expected.X, expected.Y));
                Require(stripe.Visibility == Visibility.Visible && !stripe.IsHitTestVisible &&
                    stripe.Width == expected.Width * editor.ViewportZoom && stripe.Height == expected.Height * editor.ViewportZoom &&
                    Canvas.GetLeft(stripe) == location.X && Canvas.GetTop(stripe) == location.Y && stripe.StrokeThickness == 1,
                    "Push stripe did not follow the graph-space area with a one-DIP stroke.");
            }

            void CheckFinished(bool horizontal, bool committed)
            {
                var expected = committed ? horizontal ? HorizontalCommit : VerticalCommit : Origins;
                var actual = models.Select(model => model.Location).ToArray();
                Require(actual.SequenceEqual(expected.Select(ToPoint)),
                    $"Push locations differ from WPF (horizontal={horizontal}, committed={committed}): {string.Join(" | ", actual)}.");
                Require(!editor.IsDragging && !editor.IsPushingItems && editor.PushedArea == default && stripe.Visibility == Visibility.Collapsed,
                    "Push left the stripe or drag state active.");
                if (committed)
                    Require(moves.Count == 1 && moves[0].Pushing && !moves[0].Dragging &&
                        moves[0].Args.Offset == (horizontal ? new Point(20, 0) : new Point(0, 30)) &&
                        moves[0].Args.Items.SequenceEqual(new object[] { models[1], models[3] }), "Push ItemsMoved payload differs from WPF.");
                else
                    Require(moves.Count == 0, "Cancelled push emitted ItemsMoved.");
            }
        }
        finally
        {
            NodifyEditor.AllowPushItemsCancellation = originalPushCancellation;
            NodifyEditor.AllowDraggingCancellation = originalDragCancellation;
            EditorState.EnableToggledPushingItemsMode = originalToggle;
            Host.Children.Remove(editor);
        }
    }
}

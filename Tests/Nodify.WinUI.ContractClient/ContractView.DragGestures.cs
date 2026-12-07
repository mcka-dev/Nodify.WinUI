using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Nodify.Interactivity;
using Windows.Foundation;
using Windows.System;
using Windows.Win32.UI.Input.KeyboardAndMouse;

namespace ContractClient;

public sealed partial class ContractView
{
    private async Task VerifyDragGesturesAsync(Window window)
    {
        var editor = (InputProbeEditor)((DataTemplate)Resources["InputProbeTemplate"]).LoadContent();
        editor.Processor.Clear();
        var drag = new ProbeDragState(editor);
        editor.Processor.AddHandler(drag);
        Host.Children.Add(editor);
        var focusTarget = new Button { HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top };
        Host.Children.Add(focusTarget);
        try
        {
            await WaitForAsync(() => editor.ActualWidth >= 159, "External drag editor layout");
            var start = NativePointer.ToScreen(window, editor, new Point(32, 32));
            var end = NativePointer.ToScreen(window, editor, new Point(100, 54));
            bool Captured() => editor.PointerCaptures is { Count: > 0 };

            await NativePointer.DragAsync(window, start, end, false, Captured, () => drag.Trace.Contains("move"));
            Require(drag.Trace[0] == "begin PointerPressed" && drag.Trace[^1] == "end PointerReleased" && !Captured(),
                $"Unexpected pointer drag trace: {string.Join(", ", drag.Trace)}");
            drag.Trace.Clear();
            await NativePointer.DragAsync(window, start, end, false, Captured, () => drag.Trace.Contains("move"),
                () => NativePointer.PressKeyAsync(window, end, VIRTUAL_KEY.VK_ESCAPE, null,
                    () => drag.Trace.Contains("cancel KeyUp"), "Cancel external drag on key release"));
            Require(!drag.Trace.Any(entry => entry.StartsWith("end", StringComparison.Ordinal)) && !Captured(),
                "Cancel committed the external drag or left capture active.");
            drag.Trace.Clear();
            await NativePointer.PressKeyAsync(window, start, VIRTUAL_KEY.VK_F3, null,
                () => drag.Trace.Count == 2, "Keyboard-started external drag");
            Require(drag.Trace.SequenceEqual(new[] { "begin KeyDown", "end KeyUp" }) && !Captured(),
                "The keyboard drag did not complete without pointer capture.");
            drag.Trace.Clear();
            await NativePointer.PressKeyAsync(window, start, VIRTUAL_KEY.VK_F3, null,
                WasCancelled, "Cancel keyboard drag after focus leaves",
                beforeKeyRelease: async () =>
                {
                    await WaitForAsync(() => drag.Trace.Contains("begin KeyDown"), "Start keyboard drag before moving focus");
                    Require(focusTarget.Focus(FocusState.Programmatic), "Could not move focus outside the drag owner.");
                    await WaitForAsync(WasCancelled, "Observe focus loss before releasing F3");
                });
            Require(!drag.Trace.Any(entry => entry.StartsWith("end", StringComparison.Ordinal)),
                "The keyboard drag committed after losing focus.");

            editor.Processor.Clear();
            var stack = new ProbeDragStack(editor);
            var initial = stack.State;
            editor.Processor.AddHandler(stack);
            await NativePointer.ClickAsync(window, start, false, false, () => stack.Completed);
            Require(stack.StartKind == InputEventKind.PointerPressed && ReferenceEquals(initial, stack.State) && !Captured(),
                "The stacked drag lost the initiating input or did not return to the initial state.");
            Console.WriteLine("PASS external DragState pointer and keyboard lifecycle, cancellation and nested stack transition");

            editor.Processor.Clear();
            editor.Processor.AddSharedHandlers<Nodify.NodifyEditor>(editor);
            editor.InputGestures = new EditorGestures();
            bool originalToggle = EditorState.EnableToggledSelectingMode;
            int releases = 0;
            PointerEventHandler observeRelease = (_, _) => releases++;
            editor.AddHandler(UIElement.PointerReleasedEvent, observeRelease, true);
            try
            {
                EditorState.EnableToggledSelectingMode = true;
                await NativePointer.TogglePanAsync(window, start, end,
                    async () =>
                    {
                        await WaitForAsync(() => releases >= 1, "Release after starting toggle marquee");
                        Require(editor.IsSelecting, "Releasing the first click ended toggle marquee.");
                    },
                    () => WaitForAsync(() => editor.SelectedArea.Width >= 60, "Move toggle marquee without holding the button"),
                    () => WaitForAsync(() => !editor.IsSelecting && !Captured(), "Commit toggle marquee on the second click"),
                    middleButton: false);
            }
            finally
            {
                editor.RemoveHandler(UIElement.PointerReleasedEvent, observeRelease);
                EditorState.EnableToggledSelectingMode = originalToggle;
            }
            Console.WriteLine("PASS toggle marquee tracks hover and releases capture on the second click");

            var copy = new EditorGestures();
            var combo = new KeyComboGesture(VirtualKey.F2, VirtualKey.F4);
            copy.Editor.ZoomIn.Value = new AnyGesture(new AllGestures(new KeyGesture(VirtualKey.F5), new KeyGesture(VirtualKey.F6)), combo);
            var liveBinding = editor.ActualGestures.Editor.ZoomIn;
            editor.ActualGestures.Apply(copy);
            Require(ReferenceEquals(liveBinding, editor.ActualGestures.Editor.ZoomIn), "Apply replaced a live gesture reference.");
            int triggerReleases = 0, comboReleases = 0, consumedTriggers = 0;
            editor.AddHandler(UIElement.KeyUpEvent, new KeyEventHandler((_, args) =>
            {
                if (args.OriginalKey == VirtualKey.F2)
                    triggerReleases++;
                if (args.OriginalKey == VirtualKey.F4)
                    comboReleases++;
            }), true);
            KeyEventHandler triggerObserver = ObserveTrigger;
            Host.AddHandler(UIElement.KeyUpEvent, triggerObserver, true);
            try
            {
                await NativePointer.PressKeyAsync(window, start, VIRTUAL_KEY.VK_F4, null,
                    () => comboReleases == 1, "Combo key without trigger");
                Require(editor.ViewportZoom == 1, "Combo ran without the trigger.");
                await PressComboAsync(3, 1);
                CheckZoomSteps(1);
                combo.AllowRepeatingComboKey = true;
                await PressComboAsync(5, 2);
                CheckZoomSteps(3);
                Require(consumedTriggers == 2, "The performed combo did not consume trigger release.");
                liveBinding.Unbind();
                await PressComboAsync(7, 3);
                CheckZoomSteps(3);
                Require(consumedTriggers == 2, "Unbound combo consumed trigger release.");
            }
            finally
            {
                Host.RemoveHandler(UIElement.KeyUpEvent, triggerObserver);
            }
            Console.WriteLine("PASS keyboard combo trigger, repeat, handled release, Apply and live Unbind");

            void ObserveTrigger(object sender, KeyRoutedEventArgs args)
            {
                if (args.OriginalKey == VirtualKey.F2 && args.Handled)
                    consumedTriggers++;
            }

            async Task PressComboAsync(int expectedComboReleases, int expectedTriggerReleases)
            {
                await NativePointer.PressKeyAsync(window, start, VIRTUAL_KEY.VK_F4, VIRTUAL_KEY.VK_F2,
                    () => comboReleases == expectedComboReleases, "Combo key presses",
                    additionalPresses: 1);
                await WaitForAsync(() => comboReleases == expectedComboReleases && triggerReleases == expectedTriggerReleases,
                    "Release combo and trigger keys");
            }

            void CheckZoomSteps(int steps) =>
                Require(Math.Abs(editor.ViewportZoom - Math.Pow(2, steps / 3d)) < 0.0001, $"Unexpected zoom after combo: {editor.ViewportZoom}.");

            bool WasCancelled() => drag.Trace.Any(entry => entry.StartsWith("cancel", StringComparison.Ordinal));
        }
        finally
        {
            Host.Children.Remove(focusTarget);
            Host.Children.Remove(editor);
        }
    }
}

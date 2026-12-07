using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Nodify.Interactivity;
using ItemContainer = Nodify.ItemContainer;
using Windows.Foundation;

namespace ContractClient;

public sealed partial class ContractView
{
    private async Task VerifyInputProcessorAsync(Window window, bool nativeInput)
    {
        var editor = (InputProbeEditor)((DataTemplate)Resources["InputProbeTemplate"]).LoadContent();
        var transitions = new List<string>();
        var stack = new InputElementStateStack<InputProbeEditor>(editor);
        var idle = new ProbeInputState(stack, "idle", transitions);
        var active = new ProbeInputState(stack, "active", transitions);
        var nested = new ProbeInputState(stack, "nested", transitions);
        stack.PushState(idle);
        stack.PushState(active);
        stack.PushState(nested);
        stack.PopAllStates();
        stack.PopState();
        Require(ReferenceEquals(stack.State, idle) && transitions.SequenceEqual(new[]
        {
            "idle from none", "active from idle", "nested from active", "exit nested",
            "active from nested", "exit active", "idle from active"
        }), "State stack transition order differed from WPF.");

        var creations = new List<string>();
        try
        {
            InputProcessor.Shared<InputProbeEditor>.RegisterHandlerFactory(e => CreateHandler(e, "first"));
            bool rejected = false;
            try
            {
                InputProcessor.Shared<InputProbeEditor>.RegisterHandlerFactory(e => CreateHandler(e, "duplicate"));
            }
            catch (InvalidOperationException)
            {
                rejected = true;
            }
            Require(rejected, "Duplicate input handler factory was accepted.");
            _ = new InputProcessor.Shared<InputProbeEditor>(editor);
            InputProcessor.Shared<InputProbeEditor>.ReplaceHandlerFactory<ProbeInputHandler>(e => CreateHandler(e, "replacement"));
            _ = new InputProcessor.Shared<InputProbeEditor>(editor);
            InputProcessor.Shared<InputProbeEditor>.RemoveHandlerFactory<ProbeInputHandler>();
            _ = new InputProcessor.Shared<InputProbeEditor>(editor);
            Require(creations.SequenceEqual(new[] { "first", "replacement" }), "Shared handler factory replacement changed registration order.");
        }
        finally
        {
            InputProcessor.Shared<InputProbeEditor>.ClearHandlerFactories();
        }
        Console.WriteLine("PASS input factory scope, registration, replacement and stack transitions");

        await VerifyNestedInputAsync(window, nativeInput);
        if (!nativeInput)
            return;

        Host.Children.Add(editor);
        try
        {
            await WaitForAsync(() => editor.ActualWidth == 160, "input handler editor layout");
            var position = NativePointer.ToScreen(window, editor, new Point(50, 40));
            int releases = 0;
            editor.AddHandler(UIElement.PointerReleasedEvent, new PointerEventHandler((_, _) => releases++), true);

            // The first default handler that matches owns the gesture when two bindings overlap.
            var gestures = editor.InputGestures = new EditorGestures();
            gestures.Editor.Pan.Value = gestures.Editor.Selection.Replace.Value;
            bool clearedDuringPan = false;
            bool panWon = false;
            bool selectingAtPress = false;
            bool handledAtPress = false;
            Exception? clearError = null;
            editor.Processor.AddHandler(new ProbeInputHandler(e =>
            {
                if (e.Kind != InputEventKind.PointerPressed)
                    return;
                panWon = editor.IsPanning;
                selectingAtPress = editor.IsSelecting;
                handledAtPress = e.Handled;
                try
                {
                    editor.Processor.Clear();
                    clearedDuringPan = true;
                }
                catch (Exception ex)
                {
                    clearError = ex;
                }
            }, handledEventsToo: true));
            await NativePointer.ClickAsync(window, position, false, false, () => releases == 1);
            if (clearError != null)
                throw new InvalidOperationException("Clearing the input processor during native dispatch failed.", clearError);
            Require(panWon && !selectingAtPress && handledAtPress,
                $"Conflicting gesture: pan={panWon}, selection={selectingAtPress}, handled={handledAtPress}, callback={clearedDuringPan}.");
            Require(clearedDuringPan && !editor.IsPanning && !editor.IsSelecting && editor.PointerCaptures is not { Count: > 0 },
                "Clearing handlers during a native pan retained the gesture or pointer capture.");
            Console.WriteLine("PASS conflicting gesture priority and clearing a captured pan");

            var invoked = new List<string>();
            bool nativePointerReceived = false;
            Point fromEvent = default, fromEditor = default;
            editor.Processor.AddHandler(new ProbeInputHandler(e =>
            {
                if (e.Kind != InputEventKind.PointerPressed)
                    return;
                nativePointerReceived = e.PointerArgs != null && e.KeyArgs == null && e.OriginalSource != null;
                if (e.PointerArgs != null)
                    fromEvent = editor.GetLocationInsideEditor(e.PointerArgs);
                fromEditor = editor.MouseLocation;
                invoked.Add("first");
                e.Handled = true;
            }, capture: true));
            editor.Processor.AddHandler(new ProbeInputHandler(e => { if (e.Kind == InputEventKind.PointerPressed) invoked.Add("skipped"); }));
            editor.Processor.AddHandler(new ProbeInputHandler(e =>
            {
                if (e.Kind == InputEventKind.PointerPressed && e.Handled && editor.Processor.RequiresInputCapture)
                    invoked.Add("observer");
            }, handledEventsToo: true));
            await NativePointer.ClickAsync(window, position, false, false, () => releases == 2);
            Require(nativePointerReceived, "Missing native input information.");
            CheckPoint(fromEditor, fromEvent.X, fromEvent.Y, "MouseLocation before custom handler");
            Require(invoked.SequenceEqual(new[] { "first", "observer" }), "Unexpected native handler order: " + string.Join(", ", invoked));
            Console.WriteLine("PASS handled input observer and capture aggregation");

            editor.Processor.Clear();
            editor.Processor.AddHandler(stack);
            stack.PushState(active);
            bool didCapture = false;
            PointerEventHandler capture = (_, args) => didCapture = editor.CapturePointer(args.Pointer);
            editor.AddHandler(UIElement.PointerPressedEvent, capture, true);
            try
            {
                await NativePointer.ClickAsync(window, position, false, false, () => releases == 3 && ReferenceEquals(stack.State, idle));
                Require(didCapture, "The state stack did not receive a native capture loss.");
            }
            finally
            {
                editor.RemoveHandler(UIElement.PointerPressedEvent, capture);
            }
            Console.WriteLine("PASS native capture loss returns the input stack to its initial state");

        }
        finally
        {
            Host.Children.Remove(editor);
        }

        ProbeInputHandler CreateHandler(InputProbeEditor target, string name)
        {
            Require(ReferenceEquals(target, editor), "Input factory received another element.");
            creations.Add(name);
            return new ProbeInputHandler(_ => { });
        }
    }

    private async Task VerifyNestedInputAsync(Window window, bool nativeInput)
    {
        var editor = (InputProbeEditor)((DataTemplate)Resources["InputProbeTemplate"]).LoadContent();
        Host.Children.Add(editor);
        try
        {
            var inner = new InputProbeEditor { Width = 70, Height = 50, Background = editor.Background };
            inner.Processor.Clear();
            int innerPresses = 0, outerPresses = 0;
            inner.Processor.AddHandler(new ProbeInputHandler(e =>
            {
                if (e.Kind == InputEventKind.PointerPressed)
                {
                    innerPresses++;
                    e.Handled = true;
                }
            }));
            editor.Processor.AddHandler(new ProbeInputHandler(e =>
            {
                if (e.Kind == InputEventKind.PointerPressed)
                    outerPresses++;
            }, handledEventsToo: true));
            editor.Items.Add(new ItemContainer { Content = inner });
            await WaitForAsync(() => inner.IsLoaded && inner.ActualWidth > 20 && inner.ActualHeight > 20, "nested editor layout");
            if (!nativeInput)
                return;
            var inside = NativePointer.ToScreen(window, inner, new Point(20, 20));
            await NativePointer.ClickAsync(window, inside, false, false, () => innerPresses > 0);
            Require(innerPresses == 1 && outerPresses == 0, "A nested editor gesture reached the outer input processor.");
            Console.WriteLine("PASS nested editor isolates routed native input");
        }
        finally
        {
            Host.Children.Remove(editor);
        }
    }
}

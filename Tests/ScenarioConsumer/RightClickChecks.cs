using System.Collections.ObjectModel;
using Nodify;
using Nodify.Interactivity;
using static ScenarioConsumer.ScenarioCases;
using ItemContainer = Nodify.ItemContainer;
#if SCENARIO_WPF
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.Input.KeyboardAndMouse;
using DrawingPoint = System.Drawing.Point;
#else
using ContractClient;
using Microsoft.UI;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
#endif

namespace ScenarioConsumer;

internal static class RightClickChecks
{
    internal static NodifyEditor CreateEditor()
    {
        var style = new Style(typeof(ItemContainer));
        style.Setters.Add(new Setter(FrameworkElement.WidthProperty, 96d));
        style.Setters.Add(new Setter(FrameworkElement.HeightProperty, 64d));
        style.Setters.Add(new Setter(Control.BackgroundProperty, new SolidColorBrush(Colors.SteelBlue)));
        return new NodifyEditor
        {
            ItemContainerStyle = style,
            ItemsSource = new object[] { new(), new(), new() },
            SelectedItems = new ObservableCollection<object>(),
            InputGestures = new EditorGestures(),
            DisableAutoPanning = true
        };
    }

    internal static async Task VerifyAsync(Window window, NodifyEditor editor)
    {
        var models = (object[])editor.ItemsSource;
        var selection = (ObservableCollection<object>)editor.SelectedItems!;
#if SCENARIO_WPF
        ItemContainer Container(object model) => (ItemContainer)editor.ItemContainerGenerator.ContainerFromItem(model);
#else
        ItemContainer Container(object model) => (ItemContainer)editor.ContainerFromItem(model);
#endif
        await Ready(() => models.All(model => Container(model) is { ActualWidth: > 0 }), "Arrange the right-click test nodes");
        var nodes = models.Select(Container).ToArray();
        for (int i = 0; i < nodes.Length; i++)
            nodes[i].Location = new Point(32 + 128 * i, 48);
        editor.UpdateLayout();
#if !SCENARIO_WPF
        // The first native input must follow the first XAML render, after Loaded and layout.
        var rendered = new TaskCompletionSource();
        EventHandler<object> onRendering = (_, _) => rendered.TrySetResult();
        CompositionTarget.Rendering += onRendering;
        try
        {
            await rendered.Task.WaitAsync(TimeSpan.FromSeconds(5));
        }
        finally
        {
            CompositionTarget.Rendering -= onRendering;
        }
#endif
        Require(!ItemContainer.PreserveSelectionOnRightClick, "The default preservation switch must be off.");

        try
        {
            foreach (bool preserve in new[] { false, true })
            foreach (string menu in new[] { "none", "native", "custom" })
            foreach (bool multiple in new[] { false, true })
            foreach (bool selected in new[] { false, true })
            {
                ItemContainer.PreserveSelectionOnRightClick = preserve;
                int[] initial = multiple ? [0, 1] : [0];
                int index = selected ? 0 : 2;
                int[] expected = !selected && (preserve || menu != "none") ? [index] : initial;
                await VerifyClickAsync(
                    $"right-click.{(preserve ? "preserve" : "default")}.{menu}.{(multiple ? "multiple" : "single")}.{(selected ? "selected" : "unselected")}",
                    menu, initial, index, expected);
            }

            // An explicit selection gesture takes precedence for an unselected node.
            editor.ActualGestures.ItemContainer.Selection.Append.Value =
#if SCENARIO_WPF
                new Nodify.Interactivity.MouseGesture(MouseAction.RightClick);
#else
                new MouseGesture(PointerUpdateKind.RightButtonPressed);
#endif
            await VerifyClickAsync("right-click.remapped.unselected", "native", [0, 1], 2, [0, 1, 2]);
            editor.ActualGestures.ItemContainer.Selection.Remove.Value =
                editor.ActualGestures.ItemContainer.Selection.Append.Value;
            editor.ActualGestures.ItemContainer.Selection.Append.Unbind();
            await VerifyClickAsync("right-click.remapped.selected", "native", [0, 1], 0, [0, 1]);
            ItemContainer.PreserveSelectionOnRightClick = false;
            await VerifyClickAsync("right-click.remapped.no-preserve", "none", [0, 1], 1, [0]);
        }
        finally
        {
            ItemContainer.PreserveSelectionOnRightClick = false;
        }

        async Task VerifyClickAsync(string name, string menuKind, int[] initial, int index, int[] expected)
        {
            selection.Clear();
            foreach (int i in initial)
                selection.Add(models[i]);
            Require(ReadSelection().SequenceEqual(initial), $"{name}: the test selection was not applied.");

            var target = nodes[index];
            var selectionAtOpen = Array.Empty<int>();
            int opened = 0;
            bool closed = false;
            var center = new Point(target.ActualWidth / 2, target.ActualHeight / 2);
            target.HasCustomContextMenu = menuKind == "custom";
#if SCENARIO_WPF
            var menu = new ContextMenu { Items = { new MenuItem { Header = "Node command" } } };
            menu.Opened += (_, _) => { opened++; selectionAtOpen = ReadSelection(); };
            menu.Closed += (_, _) => closed = true;
            target.ContextMenu = menuKind == "native" ? menu : null;
            bool released = false;
            MouseButtonEventHandler release = (_, args) =>
            {
                if (args.ChangedButton != MouseButton.Right)
                    return;
                released = true;
                if (menuKind == "custom")
                {
                    menu.PlacementTarget = target;
                    menu.IsOpen = true;
                }
            };
            editor.AddHandler(UIElement.MouseUpEvent, release, handledEventsToo: true);
            try
            {
                await ClickAsync(window, target.PointToScreen(center), () => released);
#else
            var menu = new MenuFlyout { Items = { new MenuFlyoutItem { Text = "Node command" } } };
            menu.Opened += (_, _) => { opened++; selectionAtOpen = ReadSelection(); };
            menu.Closed += (_, _) => closed = true;
            target.ContextFlyout = menuKind == "native" ? menu : null;
            TypedEventHandler<UIElement, ContextRequestedEventArgs> request = (_, args) =>
            {
                menu.ShowAt(target);
                args.Handled = true;
            };
            if (menuKind == "custom")
                target.ContextRequested += request;
            bool released = false;
            bool pressed = false;
            var pointerEvents = new List<string>();
            PointerEventHandler trace = (_, args) =>
            {
                var point = args.GetCurrentPoint(target);
                if (point.Properties.PointerUpdateKind != PointerUpdateKind.Other)
                    pointerEvents.Add($"{point.Properties.PointerUpdateKind} {point.Position} {args.OriginalSource?.GetType().Name}");
                pressed |= point.Properties.PointerUpdateKind == PointerUpdateKind.RightButtonPressed;
                released |= point.Properties.PointerUpdateKind == PointerUpdateKind.RightButtonReleased;
            };
            editor.AddHandler(UIElement.PointerPressedEvent, trace, handledEventsToo: true);
            editor.AddHandler(UIElement.PointerMovedEvent, trace, handledEventsToo: true);
            editor.AddHandler(UIElement.PointerReleasedEvent, trace, handledEventsToo: true);
            try
            {
                var screen = NativePointer.ToScreen(window, target, center);
                try
                {
                    await NativePointer.ClickAsync(window, screen, rightButton: true, control: false,
                        () => released || opened > 0, () => pressed);
                }
                catch (TimeoutException error)
                {
                    var hostPoint = target.TransformToVisual(null).TransformPoint(center);
                    var hits = VisualTreeHelper.FindElementsInHostCoordinates(hostPoint, editor);
                    throw new InvalidOperationException(
                        $"{name}: no right-click at {screen}; host {hostPoint}, window bounds {window.AppWindow.Position} {window.AppWindow.Size}. " +
                        $"Hits: {string.Join(", ", hits.Select(hit => hit.GetType().Name))}. {string.Join("; ", pointerEvents)}", error);
                }
#endif
                if (menuKind != "none")
                    await Ready(() => opened > 0, $"{name}: the context menu did not open.");
                int[] actual = ReadSelection();
                Require(actual.SequenceEqual(expected), $"{name}: expected [{string.Join(",", expected)}], got [{string.Join(",", actual)}].");
                Require(opened == (menuKind == "none" ? 0 : 1), $"{name}: unexpected menu open count {opened}.");
                Require(opened == 0 || selectionAtOpen.SequenceEqual(expected), $"{name}: menu opened for the wrong selection.");
                Require(nodes.Select((node, i) => node.IsSelected == actual.Contains(i)).All(match => match),
                    $"{name}: container selection differs from the selected items.");
                Console.WriteLine($"SCENARIO {name}={string.Join(",", actual)};opens:{opened};menu-selection:{string.Join(",", selectionAtOpen)}");
            }
            finally
            {
#if SCENARIO_WPF
                editor.RemoveHandler(UIElement.MouseUpEvent, release);
                if (menu.IsOpen)
                    menu.IsOpen = false;
                target.ClearValue(FrameworkElement.ContextMenuProperty);
#else
                editor.RemoveHandler(UIElement.PointerPressedEvent, trace);
                editor.RemoveHandler(UIElement.PointerMovedEvent, trace);
                editor.RemoveHandler(UIElement.PointerReleasedEvent, trace);
                if (menuKind == "custom")
                    target.ContextRequested -= request;
                if (opened != 0)
                    menu.Hide();
                target.ClearValue(UIElement.ContextFlyoutProperty);
#endif
                target.HasCustomContextMenu = false;
                if (opened != 0)
                    await Ready(() => closed, $"{name}: the menu did not close.");
            }
        }

        int[] ReadSelection() => selection.Select(node => Array.IndexOf(models, node)).Order().ToArray();
    }

    private static async Task Ready(Func<bool> ready, string action)
    {
        var timer = System.Diagnostics.Stopwatch.StartNew();
        while (!ready())
        {
            Require(timer.Elapsed < TimeSpan.FromSeconds(5), action);
            await Task.Delay(20);
        }
    }

#if SCENARIO_WPF
    private static async Task ClickAsync(Window window, Point screen, Func<bool> released)
    {
        var handle = new HWND(new WindowInteropHelper(window).Handle);
        window.Activate();
        await Ready(() => PInvoke.GetForegroundWindow() == handle, "The WPF test window needs desktop focus.");
        var point = new DrawingPoint((int)Math.Round(screen.X), (int)Math.Round(screen.Y));
        Require(PInvoke.WindowFromPoint(point) == handle, "The WPF test window does not own the click position.");
        Require(PInvoke.GetCursorPos(out DrawingPoint previous), "Unable to query the cursor.");
        try
        {
            Require(PInvoke.SetCursorPos(point.X, point.Y), "Unable to move the cursor.");
            // WPF can handle a queued mouse move after a button batch sent in the same dispatcher turn.
            await Task.Delay(50);
            Require(PInvoke.GetCursorPos(out DrawingPoint ready) && ready == point,
                "The cursor moved before the WPF test click.");
            var down = new INPUT { type = INPUT_TYPE.INPUT_MOUSE };
            down.Anonymous.mi.dwFlags = MOUSE_EVENT_FLAGS.MOUSEEVENTF_RIGHTDOWN;
            var up = down;
            up.Anonymous.mi.dwFlags = MOUSE_EVENT_FLAGS.MOUSEEVENTF_RIGHTUP;
            Require(PInvoke.SendInput([down, up], Marshal.SizeOf<INPUT>()) == 2, "Windows rejected the WPF test input.");
            await Ready(released, "The WPF node did not receive a native right-click.");
        }
        finally
        {
            if (PInvoke.GetCursorPos(out DrawingPoint current) && current == point)
                PInvoke.SetCursorPos(previous.X, previous.Y);
        }
    }
#endif
}

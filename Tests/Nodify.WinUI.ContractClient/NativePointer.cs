using System.Runtime.InteropServices;
using Microsoft.UI.Xaml;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.Input.KeyboardAndMouse;
using Windows.Win32.UI.WindowsAndMessaging;
using DrawingPoint = System.Drawing.Point;

namespace ContractClient;

internal static partial class NativePointer
{
    internal static DrawingPoint ToScreen(Window window, FrameworkElement element, Windows.Foundation.Point local)
    {
        var client = element.TransformToVisual(window.Content).TransformPoint(local);
        var screen = element.XamlRoot.CoordinateConverter.ConvertLocalToScreen(client);
        return new DrawingPoint(screen.X, screen.Y);
    }

    internal static Task ClickAsync(Window window, DrawingPoint position, bool rightButton, bool control, Func<bool> released,
        Func<bool>? pressed = null)
        => WithPointerAsync(window, position, position, async _ =>
        {
            var down = Mouse(rightButton ? MOUSE_EVENT_FLAGS.MOUSEEVENTF_RIGHTDOWN : MOUSE_EVENT_FLAGS.MOUSEEVENTF_LEFTDOWN);
            var up = Mouse(rightButton ? MOUSE_EVENT_FLAGS.MOUSEEVENTF_RIGHTUP : MOUSE_EVENT_FLAGS.MOUSEEVENTF_LEFTUP);
            await WithControlAsync(control, async () =>
            {
                if (pressed == null)
                {
                    Send([down, up]);
                }
                else
                {
                    RequireInput(PInvoke.SetCursorPos(position.X, position.Y) &&
                        PInvoke.GetCursorPos(out DrawingPoint current) && current == position,
                        $"Unable to place the cursor at {position}.");
                    await Task.Delay(50);
                    Send([down]);
                    try
                    {
                        await WaitForAsync(pressed, "Waiting for the item's native pointer press");
                    }
                    finally
                    {
                        Send([up]);
                    }
                }
                await WaitForAsync(released, "Waiting for the item's native pointer release");
            });
        });

    internal static Task WheelAsync(Window window, DrawingPoint position, Func<bool> updated, bool control = false)
        => WithPointerAsync(window, position, position, async _ =>
        {
            var wheel = Mouse(MOUSE_EVENT_FLAGS.MOUSEEVENTF_WHEEL);
            wheel.Anonymous.mi.mouseData = 120;
            await WithControlAsync(control, async () =>
            {
                Send([wheel]);
                await WaitForAsync(updated, "Waiting for the wheel update");
            });
        });

    internal static Task DragAsync(Window window, DrawingPoint start, DrawingPoint end,
        bool middleButton, Func<bool> captured, Func<bool> moved, Func<Task>? beforeRelease = null,
        bool settleCursor = false, bool control = false)
        => WithPointerAsync(window, start, end, handle => WithControlAsync(control, async () =>
        {
            if (settleCursor)
                await Task.Delay(50);
            Send([Mouse(middleButton ? MOUSE_EVENT_FLAGS.MOUSEEVENTF_MIDDLEDOWN : MOUSE_EVENT_FLAGS.MOUSEEVENTF_LEFTDOWN)]);
            try
            {
                await WaitForAsync(captured, "Waiting for pointer capture");
                for (int step = 1; step <= 4; step++)
                {
                    Move(handle, new DrawingPoint(start.X + (end.X - start.X) * step / 4, start.Y + (end.Y - start.Y) * step / 4));
                    await Task.Delay(20);
                }
                await WaitForAsync(moved, "Waiting for drag movement");
                if (beforeRelease != null)
                    await beforeRelease();
            }
            finally
            {
                Send([Mouse(middleButton ? MOUSE_EVENT_FLAGS.MOUSEEVENTF_MIDDLEUP : MOUSE_EVENT_FLAGS.MOUSEEVENTF_LEFTUP)]);
            }
            await WaitForAsync(() => !captured(), "Waiting for drag completion");
        }));

    private static async Task WithControlAsync(bool control, Func<Task> action)
    {
        if (control)
            Send([ControlKey(false)]);
        try
        {
            await action();
        }
        finally
        {
            if (control)
                Send([ControlKey(true)]);
        }
    }

    private static async Task WaitForAsync(Func<bool> ready, string action)
    {
        var timeout = System.Diagnostics.Stopwatch.StartNew();
        while (!ready())
        {
            if (timeout.Elapsed >= TimeSpan.FromSeconds(5))
                throw new TimeoutException(action);
            await Task.Delay(20);
        }
    }

    private static void RequireInput(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }

    private static async Task WithPointerAsync(Window window, DrawingPoint start, DrawingPoint end, Func<HWND, Task> action)
    {
        var handle = new HWND(WinRT.Interop.WindowNative.GetWindowHandle(window));
        if (PInvoke.GetForegroundWindow() != handle)
        {
            window.Activate();
            PInvoke.SetForegroundWindow(handle);
        }
        var foreground = PInvoke.GetForegroundWindow();
        PInvoke.GetWindowThreadProcessId(foreground, out var processId);
        string foregroundProcess;
        try
        {
            using var process = System.Diagnostics.Process.GetProcessById((int)processId);
            foregroundProcess = process.ProcessName;
        }
        catch (ArgumentException)
        {
            foregroundProcess = "exited";
        }
        await WaitForAsync(() => PInvoke.GetForegroundWindow() == handle,
            $"Test window {handle} must be in the foreground for input (active HWND {foreground}, {foregroundProcess}, PID {processId})");
        RequireInput(PInvoke.GetCursorPos(out DrawingPoint previous), "Unable to query the cursor.");
        try
        {
            Move(handle, start);
            await action(handle);
        }
        finally
        {
            // Leave a cursor that the user moved during the test at its new position.
            if (PInvoke.GetCursorPos(out DrawingPoint current) && (current == start || current == end))
                PInvoke.SetCursorPos(previous.X, previous.Y);
        }
    }

    private static void Move(HWND handle, DrawingPoint position, bool avoidCoalescing = false)
    {
        var hit = PInvoke.WindowFromPoint(position);
        RequireInput(PInvoke.GetForegroundWindow() == handle && (hit == handle || PInvoke.IsChild(handle, hit)),
            $"The test window does not own the pointer position {position}.");
        var move = Mouse(MOUSE_EVENT_FLAGS.MOUSEEVENTF_MOVE | MOUSE_EVENT_FLAGS.MOUSEEVENTF_ABSOLUTE | MOUSE_EVENT_FLAGS.MOUSEEVENTF_VIRTUALDESK);
        if (avoidCoalescing)
            move.Anonymous.mi.dwFlags |= MOUSE_EVENT_FLAGS.MOUSEEVENTF_MOVE_NOCOALESCE;
        move.Anonymous.mi.dx = AbsoluteCoordinate(position.X, SYSTEM_METRICS_INDEX.SM_XVIRTUALSCREEN, SYSTEM_METRICS_INDEX.SM_CXVIRTUALSCREEN);
        move.Anonymous.mi.dy = AbsoluteCoordinate(position.Y, SYSTEM_METRICS_INDEX.SM_YVIRTUALSCREEN, SYSTEM_METRICS_INDEX.SM_CYVIRTUALSCREEN);
        Send([move]);
    }

    private static int AbsoluteCoordinate(int value, SYSTEM_METRICS_INDEX origin, SYSTEM_METRICS_INDEX span) =>
        (int)((value - PInvoke.GetSystemMetrics(origin) + 0.5) * 65536 / PInvoke.GetSystemMetrics(span));

    private static void Send(INPUT[] inputs) =>
        RequireInput(PInvoke.SendInput(inputs, Marshal.SizeOf<INPUT>()) == inputs.Length, "Windows rejected the test input.");

    private static INPUT Mouse(MOUSE_EVENT_FLAGS flags)
    {
        var input = new INPUT { type = INPUT_TYPE.INPUT_MOUSE };
        input.Anonymous.mi.dwFlags = flags;
        return input;
    }

    private static INPUT ControlKey(bool release)
    {
        var input = new INPUT { type = INPUT_TYPE.INPUT_KEYBOARD };
        input.Anonymous.ki.wVk = VIRTUAL_KEY.VK_CONTROL;
        input.Anonymous.ki.dwFlags = release ? KEYBD_EVENT_FLAGS.KEYEVENTF_KEYUP : 0;
        return input;
    }
}

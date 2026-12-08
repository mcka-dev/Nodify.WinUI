using System.Diagnostics;
using System.Runtime.InteropServices;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.Input.KeyboardAndMouse;
#if !SCENARIO_WPF
using Windows.Win32.UI.WindowsAndMessaging;
#endif
using DrawingPoint = System.Drawing.Point;
#if SCENARIO_WPF
using System.Windows;
using System.Windows.Interop;
#else
using Microsoft.UI.Xaml;
#endif

namespace ScenarioConsumer;

internal sealed class CalculatorGifInput(Window window)
{
    private DrawingPoint? _lastPress;
    private long _pressTime;

    internal DrawingPoint Center(FrameworkElement element)
    {
        if (element.ActualWidth <= 0 || element.ActualHeight <= 0)
            throw new InvalidOperationException($"{element.GetType().Name} has no clickable area.");
        return Screen(element, element.ActualWidth / 2, element.ActualHeight / 2);
    }

    internal DrawingPoint Screen(FrameworkElement element, double x, double y)
    {
#if SCENARIO_WPF
        var position = element.PointToScreen(new Point(x, y));
        return new DrawingPoint((int)Math.Round(position.X), (int)Math.Round(position.Y));
#else
        var position = element.TransformToVisual(window.Content).TransformPoint(new Windows.Foundation.Point(x, y));
        var screen = element.XamlRoot.CoordinateConverter.ConvertLocalToScreen(position);
        return new DrawingPoint(screen.X, screen.Y);
#endif
    }

    internal Task ClickAsync(DrawingPoint point, bool right = false) => UsePointerAsync(point, point, async () =>
    {
        Send([Mouse(right ? MOUSE_EVENT_FLAGS.MOUSEEVENTF_RIGHTDOWN : MOUSE_EVENT_FLAGS.MOUSEEVENTF_LEFTDOWN)]);
        try
        {
            await Task.Delay(30);
        }
        finally
        {
            Send([Mouse(right ? MOUSE_EVENT_FLAGS.MOUSEEVENTF_RIGHTUP : MOUSE_EVENT_FLAGS.MOUSEEVENTF_LEFTUP)]);
        }
        await Task.Delay(35);
    });

#if SCENARIO_WPF
    internal Task DragAsync(DrawingPoint from, DrawingPoint to, Func<Task>? beforeRelease = null) =>
        UsePointerAsync(from, to, async () =>
        {
            Send([Mouse(MOUSE_EVENT_FLAGS.MOUSEEVENTF_LEFTDOWN)]);
            try
            {
                for (int step = 1; step <= 6; step++)
                {
                    await Task.Delay(30);
                    Place(new DrawingPoint(from.X + (to.X - from.X) * step / 6, from.Y + (to.Y - from.Y) * step / 6));
                }
                if (beforeRelease != null)
                    await beforeRelease();
                else
                    await Task.Delay(50);
            }
            finally
            {
                Send([Mouse(MOUSE_EVENT_FLAGS.MOUSEEVENTF_LEFTUP)]);
            }
        });
#else
    internal static void PressEnter()
    {
        Check(Owns(PInvoke.GetForegroundWindow()), "Calculator must own keyboard focus.");
        Send([Key(VIRTUAL_KEY.VK_RETURN), Key(VIRTUAL_KEY.VK_RETURN, KEYBD_EVENT_FLAGS.KEYEVENTF_KEYUP)]);
    }
#endif

    internal static void ReplaceText(string text)
    {
        Check(Owns(PInvoke.GetForegroundWindow()), "Calculator must own keyboard focus.");
        var keys = new List<INPUT>
        {
            Key(VIRTUAL_KEY.VK_CONTROL), Key(VIRTUAL_KEY.VK_A),
            Key(VIRTUAL_KEY.VK_A, KEYBD_EVENT_FLAGS.KEYEVENTF_KEYUP),
            Key(VIRTUAL_KEY.VK_CONTROL, KEYBD_EVENT_FLAGS.KEYEVENTF_KEYUP)
        };
        foreach (char character in text)
        {
            keys.Add(Key(0, KEYBD_EVENT_FLAGS.KEYEVENTF_UNICODE, character));
            keys.Add(Key(0, KEYBD_EVENT_FLAGS.KEYEVENTF_UNICODE | KEYBD_EVENT_FLAGS.KEYEVENTF_KEYUP, character));
        }

        // Commit text in editors using LostFocus, such as WPF Calculator.
        keys.Add(Key(VIRTUAL_KEY.VK_TAB));
        keys.Add(Key(VIRTUAL_KEY.VK_TAB, KEYBD_EVENT_FLAGS.KEYEVENTF_KEYUP));
        Send([.. keys]);
    }

    internal async Task ActivateAsync()
    {
        if (!Owns(PInvoke.GetForegroundWindow()))
        {
            window.Activate();
#if SCENARIO_WPF
            PInvoke.SetForegroundWindow(new HWND(new WindowInteropHelper(window).Handle));
#else
            PInvoke.SetForegroundWindow(new HWND(WinRT.Interop.WindowNative.GetWindowHandle(window)));
#endif
        }
        await WaitForAsync(() => Owns(PInvoke.GetForegroundWindow()), "activate the Calculator test window");
    }

    private async Task UsePointerAsync(DrawingPoint start, DrawingPoint end, Func<Task> action)
    {
        await ActivateAsync();
        if (_lastPress == start)
        {
            long remaining = PInvoke.GetDoubleClickTime() + 20 - (Environment.TickCount64 - _pressTime);
            if (remaining > 0)
                await Task.Delay(TimeSpan.FromMilliseconds(remaining));
        }
        Check(PInvoke.GetCursorPos(out DrawingPoint previous), "Unable to query the cursor.");
        try
        {
            Place(start);
            await Task.Delay(50);
            Check(PInvoke.GetCursorPos(out DrawingPoint current), "Unable to verify the cursor position.");
            if (current != start)
                Place(start);
            _lastPress = start;
            _pressTime = Environment.TickCount64;
            await action();
        }
        finally
        {
            if (PInvoke.GetCursorPos(out DrawingPoint current) && (current == start || current == end))
                PInvoke.SetCursorPos(previous.X, previous.Y);
        }
    }

    private static void Place(DrawingPoint position)
    {
        Check(Owns(PInvoke.GetForegroundWindow()) && Owns(PInvoke.WindowFromPoint(position)),
            $"Calculator does not own the pointer position {position}.");
        Check(PInvoke.SetCursorPos(position.X, position.Y), "Unable to position the cursor.");
#if !SCENARIO_WPF
        var move = Mouse(MOUSE_EVENT_FLAGS.MOUSEEVENTF_MOVE | MOUSE_EVENT_FLAGS.MOUSEEVENTF_ABSOLUTE |
            MOUSE_EVENT_FLAGS.MOUSEEVENTF_VIRTUALDESK | MOUSE_EVENT_FLAGS.MOUSEEVENTF_MOVE_NOCOALESCE);
        move.Anonymous.mi.dx = Absolute(position.X, SYSTEM_METRICS_INDEX.SM_XVIRTUALSCREEN, SYSTEM_METRICS_INDEX.SM_CXVIRTUALSCREEN);
        move.Anonymous.mi.dy = Absolute(position.Y, SYSTEM_METRICS_INDEX.SM_YVIRTUALSCREEN, SYSTEM_METRICS_INDEX.SM_CYVIRTUALSCREEN);
        Send([move]);
#endif
    }

#if !SCENARIO_WPF
    private static int Absolute(int value, SYSTEM_METRICS_INDEX origin, SYSTEM_METRICS_INDEX span) =>
        (int)((value - PInvoke.GetSystemMetrics(origin) + 0.5) * 65536 / PInvoke.GetSystemMetrics(span));
#endif

    private static bool Owns(HWND handle)
    {
        PInvoke.GetWindowThreadProcessId(handle, out uint process);
        return process == Environment.ProcessId;
    }

    internal static async Task WaitForAsync(Func<bool> ready, string condition)
    {
        var timer = Stopwatch.StartNew();
        while (!ready())
        {
            if (timer.Elapsed >= TimeSpan.FromSeconds(5))
                throw new TimeoutException($"Calculator GIF: {condition}");
            await Task.Delay(20);
        }
    }

    private static void Send(INPUT[] inputs) =>
        Check(PInvoke.SendInput(inputs, Marshal.SizeOf<INPUT>()) == inputs.Length, "Windows rejected Calculator test input.");

    private static INPUT Mouse(MOUSE_EVENT_FLAGS flags)
    {
        var input = new INPUT { type = INPUT_TYPE.INPUT_MOUSE };
        input.Anonymous.mi.dwFlags = flags;
        return input;
    }

    private static INPUT Key(VIRTUAL_KEY key, KEYBD_EVENT_FLAGS flags = 0, ushort character = 0)
    {
        var input = new INPUT { type = INPUT_TYPE.INPUT_KEYBOARD };
        input.Anonymous.ki.wVk = key;
        input.Anonymous.ki.wScan = character;
        input.Anonymous.ki.dwFlags = flags;
        return input;
    }

    private static void Check(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}

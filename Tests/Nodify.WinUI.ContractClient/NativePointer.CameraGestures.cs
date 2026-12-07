using Microsoft.UI.Xaml;
using Windows.Win32.UI.Input.KeyboardAndMouse;
using DrawingPoint = System.Drawing.Point;

namespace ContractClient;

internal static partial class NativePointer
{
    internal static Task TogglePanAsync(Window window, DrawingPoint start, DrawingPoint end,
        Func<Task> afterFirstClick, Func<Task> afterMove, Func<Task> afterSecondClick, bool middleButton = true) =>
        WithPointerAsync(window, start, end, async handle =>
        {
            var down = Mouse(middleButton ? MOUSE_EVENT_FLAGS.MOUSEEVENTF_MIDDLEDOWN : MOUSE_EVENT_FLAGS.MOUSEEVENTF_LEFTDOWN);
            var up = Mouse(middleButton ? MOUSE_EVENT_FLAGS.MOUSEEVENTF_MIDDLEUP : MOUSE_EVENT_FLAGS.MOUSEEVENTF_LEFTUP);
            Send([down, up]);
            await afterFirstClick();
            Move(handle, end);
            await afterMove();
            Send([down, up]);
            await afterSecondClick();
        });

    internal static Task PressKeyAsync(Window window, DrawingPoint position, VIRTUAL_KEY key,
        VIRTUAL_KEY? modifier, Func<bool> completed, string operation, int additionalPresses = 0,
        Func<Task>? beforeKeyRelease = null) =>
        WithPointerAsync(window, position, position, async _ =>
        {
            if (modifier.HasValue)
                Send([KeyInput(modifier.Value, false)]);
            try
            {
                if (beforeKeyRelease == null)
                    Send([KeyInput(key, false), KeyInput(key, true)]);
                else
                {
                    Send([KeyInput(key, false)]);
                    try
                    {
                        await beforeKeyRelease();
                    }
                    finally
                    {
                        Send([KeyInput(key, true)]);
                    }
                }
                for (int i = 0; i < additionalPresses; i++)
                    Send([KeyInput(key, false), KeyInput(key, true)]);
                await ContractView.WaitForAsync(completed, operation);
            }
            finally
            {
                if (modifier.HasValue)
                    Send([KeyInput(modifier.Value, true)]);
            }
        });

    private static INPUT KeyInput(VIRTUAL_KEY key, bool release)
    {
        var input = new INPUT { type = INPUT_TYPE.INPUT_KEYBOARD };
        input.Anonymous.ki.wVk = key;
        input.Anonymous.ki.dwFlags = release ? KEYBD_EVENT_FLAGS.KEYEVENTF_KEYUP : 0;
        // Dedicated navigation keys carry E0. Without it Windows can translate
        // keypad navigation keys by temporarily releasing Shift when Num Lock is on.
        if (key is VIRTUAL_KEY.VK_HOME or VIRTUAL_KEY.VK_LEFT or VIRTUAL_KEY.VK_RIGHT or VIRTUAL_KEY.VK_UP or VIRTUAL_KEY.VK_DOWN)
            input.Anonymous.ki.dwFlags |= KEYBD_EVENT_FLAGS.KEYEVENTF_EXTENDEDKEY;
        return input;
    }
}

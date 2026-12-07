using Microsoft.UI.Xaml;
using Windows.Win32.UI.Input.KeyboardAndMouse;
using DrawingPoint = System.Drawing.Point;

namespace ContractClient;

internal static partial class NativePointer
{
    internal static Task PushAsync(Window window, DrawingPoint start, DrawingPoint threshold, DrawingPoint end,
        Func<bool> captured, Func<bool> directionSet, Func<bool> moved, Func<Task>? beforeRelease = null) =>
        WithPointerAsync(window, start, end, async handle =>
        {
            Send([KeyInput(VIRTUAL_KEY.VK_CONTROL, false), KeyInput(VIRTUAL_KEY.VK_SHIFT, false),
                Mouse(MOUSE_EVENT_FLAGS.MOUSEEVENTF_LEFTDOWN)]);
            bool modifiersDown = true;
            try
            {
                await ContractView.WaitForAsync(captured, "Capture push gesture with Ctrl+Shift+left button");
                Move(handle, threshold, avoidCoalescing: true);
                await ContractView.WaitForAsync(directionSet, "Push direction after passing its threshold");
                Move(handle, end, avoidCoalescing: true);
                await ContractView.WaitForAsync(moved, "Move the push area");
                ReleaseModifiers();
                modifiersDown = false;
                if (beforeRelease != null)
                    await beforeRelease();
            }
            finally
            {
                if (modifiersDown)
                    ReleaseModifiers();
                Send([Mouse(MOUSE_EVENT_FLAGS.MOUSEEVENTF_LEFTUP)]);
            }
            await ContractView.WaitForAsync(() => !captured(), "Release push pointer capture");
        });

    private static void ReleaseModifiers() =>
        Send([KeyInput(VIRTUAL_KEY.VK_SHIFT, true), KeyInput(VIRTUAL_KEY.VK_CONTROL, true)]);
}

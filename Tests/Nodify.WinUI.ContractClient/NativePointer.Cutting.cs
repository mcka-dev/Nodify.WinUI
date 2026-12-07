using Microsoft.UI.Xaml;
using Windows.Win32.UI.Input.KeyboardAndMouse;
using DrawingPoint = System.Drawing.Point;

namespace ContractClient;

internal static partial class NativePointer
{
    internal static Task CutAsync(Window window, DrawingPoint start, DrawingPoint end,
        Func<bool> captured, Func<bool> moved, Func<Task>? beforeRelease = null) =>
        WithPointerAsync(window, start, end, async handle =>
        {
            Send([KeyInput(VIRTUAL_KEY.VK_MENU, false), KeyInput(VIRTUAL_KEY.VK_SHIFT, false),
                Mouse(MOUSE_EVENT_FLAGS.MOUSEEVENTF_LEFTDOWN)]);
            bool modifiersDown = true;
            try
            {
                await ContractView.WaitForAsync(captured, "Capture the Alt+Shift cutting gesture");
                Move(handle, end, avoidCoalescing: true);
                await ContractView.WaitForAsync(moved, "Move the cutting line across connections");
                ReleaseCutModifiers();
                modifiersDown = false;
                if (beforeRelease != null)
                    await beforeRelease();
            }
            finally
            {
                if (modifiersDown)
                    ReleaseCutModifiers();
                Send([Mouse(MOUSE_EVENT_FLAGS.MOUSEEVENTF_LEFTUP)]);
            }
            await ContractView.WaitForAsync(() => !captured(), "Release the cutting pointer capture");
        });

    private static void ReleaseCutModifiers() =>
        Send([KeyInput(VIRTUAL_KEY.VK_SHIFT, true), KeyInput(VIRTUAL_KEY.VK_MENU, true)]);
}

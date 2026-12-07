using Microsoft.UI.Xaml;
using Windows.Win32.UI.Input.KeyboardAndMouse;
using DrawingPoint = System.Drawing.Point;

namespace ContractClient;

internal static partial class NativePointer
{
    internal static Task DragGroupAsync(Window window, DrawingPoint start, DrawingPoint threshold, DrawingPoint end,
        bool shift, Func<bool> captured, Func<bool> dragging, Func<bool> moved, Func<Task>? beforeRelease = null,
        bool settleCursor = false) =>
        WithPointerAsync(window, start, end, async handle =>
        {
            if (settleCursor)
                await Task.Delay(50);
            if (shift)
                Send([KeyInput(VIRTUAL_KEY.VK_SHIFT, false)]);
            try
            {
                Send([Mouse(MOUSE_EVENT_FLAGS.MOUSEEVENTF_LEFTDOWN)]);
                try
                {
                    await ContractView.WaitForAsync(captured, "Capture the grouping node header");
                    Move(handle, threshold, avoidCoalescing: true);
                    await ContractView.WaitForAsync(dragging, "Start moving the group");
                    Move(handle, end, avoidCoalescing: true);
                    await ContractView.WaitForAsync(moved, "Preview the group displacement");
                    if (beforeRelease != null)
                        await beforeRelease();
                }
                finally
                {
                    Send([Mouse(MOUSE_EVENT_FLAGS.MOUSEEVENTF_LEFTUP)]);
                }
            }
            finally
            {
                if (shift)
                    Send([KeyInput(VIRTUAL_KEY.VK_SHIFT, true)]);
            }
            await ContractView.WaitForAsync(() => !captured(), "Release the grouping node header capture");
        });
}

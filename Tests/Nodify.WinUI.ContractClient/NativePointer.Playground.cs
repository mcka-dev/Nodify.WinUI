using Microsoft.UI.Xaml;
using Windows.Win32.UI.Input.KeyboardAndMouse;
using DrawingPoint = System.Drawing.Point;

namespace ContractClient;

internal static partial class NativePointer
{
    internal static Task RetargetPlaygroundAsync(Window window, DrawingPoint start, DrawingPoint end,
        Func<bool> active, Func<bool> previewed, bool sticky = false, Func<Task>? beforeCommit = null) =>
        WithPointerAsync(window, start, end, async handle =>
        {
            var down = Mouse(MOUSE_EVENT_FLAGS.MOUSEEVENTF_LEFTDOWN);
            var up = Mouse(MOUSE_EVENT_FLAGS.MOUSEEVENTF_LEFTUP);
            var controlDown = ControlKey(false);
            var controlUp = ControlKey(true);
            await Task.Delay(50);
            Send([controlDown, down]);
            try
            {
                await ContractView.WaitForAsync(active, "Playground Ctrl+left retarget acquisition");
                Send(sticky ? [controlUp, up] : [controlUp]);
                Move(handle, end);
                await ContractView.WaitForAsync(previewed, "Playground snapped retarget preview");
                if (beforeCommit != null)
                    await beforeCommit();
                else if (sticky)
                    Send([controlDown, down, controlUp, up]);
            }
            finally
            {
                Send([controlUp, up]);
            }
            await ContractView.WaitForAsync(() => !active(), "Playground retarget completion");
        });
}

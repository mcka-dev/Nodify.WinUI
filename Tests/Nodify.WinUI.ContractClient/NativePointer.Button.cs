using Microsoft.UI.Xaml;
using Windows.Win32.UI.Input.KeyboardAndMouse;
using DrawingPoint = System.Drawing.Point;

namespace ContractClient;

internal static partial class NativePointer
{
    internal static Task ClickButtonAsync(Window window, DrawingPoint point, string command, Func<bool> completed) =>
        WithPointerAsync(window, point, point, async _ =>
        {
            await Task.Delay(60);
            Send([Mouse(MOUSE_EVENT_FLAGS.MOUSEEVENTF_LEFTDOWN)]);
            try
            {
                await Task.Delay(35);
            }
            finally
            {
                Send([Mouse(MOUSE_EVENT_FLAGS.MOUSEEVENTF_LEFTUP)]);
            }
            await ContractView.WaitForAsync(completed, $"The {command} button must handle the click");
        });
}

using Microsoft.UI.Xaml;
using Windows.Win32;
using Windows.Win32.UI.Input.KeyboardAndMouse;
using DrawingPoint = System.Drawing.Point;

namespace ContractClient;

internal static partial class NativePointer
{
    internal static Task ClickConnectionAsync(Window window, DrawingPoint position, Func<bool> completed,
        bool doubleClick = false, VIRTUAL_KEY? modifier = null) =>
        WithPointerAsync(window, position, position, async _ =>
        {
            // Don't let the preceding selection click consume the first click of this pair.
            if (doubleClick)
                await Task.Delay(TimeSpan.FromMilliseconds(PInvoke.GetDoubleClickTime() + 30));

            var down = Mouse(MOUSE_EVENT_FLAGS.MOUSEEVENTF_LEFTDOWN);
            var up = Mouse(MOUSE_EVENT_FLAGS.MOUSEEVENTF_LEFTUP);
            if (modifier is { } key)
                Send([KeyInput(key, false)]);
            try
            {
                Send([down, up]);
                if (doubleClick)
                {
                    await Task.Delay(45);
                    Send([down, up]);
                }
                await ContractView.WaitForAsync(completed, doubleClick ? "Native connection double click" : "Native connection click");
            }
            finally
            {
                if (modifier is { } released)
                    Send([KeyInput(released, true)]);
            }
        });
}

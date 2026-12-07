using Microsoft.UI.Xaml;
using Windows.Win32.UI.Input.KeyboardAndMouse;
using DrawingPoint = System.Drawing.Point;

namespace ContractClient;

internal static partial class NativePointer
{
    internal static Task ClickCalculatorAsync(Window window, DrawingPoint point, Func<bool> completed) =>
        WithPointerAsync(window, point, point, async _ =>
        {
            await Task.Delay(50);
            Send([Mouse(MOUSE_EVENT_FLAGS.MOUSEEVENTF_LEFTDOWN), Mouse(MOUSE_EVENT_FLAGS.MOUSEEVENTF_LEFTUP)]);
            await ContractView.WaitForAsync(completed, "The Calculator must handle the click");
        });

    internal static Task DragPaletteItemAsync(Window window, DrawingPoint start, DrawingPoint end,
        Func<bool> dragStarted) =>
        WithPointerAsync(window, start, end, async handle =>
        {
            await Task.Delay(30);
            Send([Mouse(MOUSE_EVENT_FLAGS.MOUSEEVENTF_LEFTDOWN)]);
            try
            {
                await Task.Delay(30);
                var threshold = new DrawingPoint(start.X + 20, start.Y + 4);
                Move(handle, threshold, avoidCoalescing: true);
                await ContractView.WaitForAsync(dragStarted, "Starting the operation palette drag");
                for (int step = 1; step <= 4; step++)
                {
                    await Task.Delay(35);
                    Move(handle, new DrawingPoint(threshold.X + (end.X - threshold.X) * step / 4,
                        threshold.Y + (end.Y - threshold.Y) * step / 4), avoidCoalescing: true);
                }
                await Task.Delay(60);
            }
            finally
            {
                Send([Mouse(MOUSE_EVENT_FLAGS.MOUSEEVENTF_LEFTUP)]);
            }
        });
}

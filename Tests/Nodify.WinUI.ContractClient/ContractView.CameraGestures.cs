using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Nodify;
using Nodify.Interactivity;
using Windows.Foundation;
using Windows.Win32.UI.Input.KeyboardAndMouse;

namespace ContractClient;

public sealed partial class ContractView
{
    private static async Task CheckCameraGesturesAsync(Window window, NodifyEditor editor)
    {
        var start = NativePointer.ToScreen(window, editor, new Point(60, 45));
        var end = NativePointer.ToScreen(window, editor, new Point(84, 55));
        var mapping = editor.ActualGestures.Editor;
        bool oldToggle = EditorState.EnableToggledPanningMode;
        bool oldZoomWhilePanning = EditorState.AllowZoomingWhilePanning;
        bool oldWheelPan = mapping.PanWithMouseWheel;
        int releases = 0, wheels = 0;
        PointerEventHandler released = (_, _) => releases++;
        PointerEventHandler wheeled = (_, _) => wheels++;
        editor.AddHandler(UIElement.PointerReleasedEvent, released, true);
        editor.AddHandler(UIElement.PointerWheelChangedEvent, wheeled, true);
        try
        {
            editor.ResetViewport(animated: false);
            mapping.PanWithMouseWheel = false;
            EditorState.EnableToggledPanningMode = true;
            EditorState.AllowZoomingWhilePanning = false;
            await NativePointer.TogglePanAsync(window, start, end,
                async () =>
                {
                    await WaitForAsync(() => releases > 0, "First middle-button release");
                    Require(editor.IsPanning, "First release ended toggle panning.");
                },
                async () =>
                {
                    await WaitForAsync(() => editor.ViewportLocation.X < -10, "Toggle pan with no mouse button held");
                    CheckPoint(editor.ViewportLocation, -24, -10, "Button-free pan", 1.5);
                    await NativePointer.WheelAsync(window, end, () => wheels > 0);
                    Require(editor.ViewportZoom == 1, "Wheel zoomed during pan with AllowZoomingWhilePanning disabled.");
                    EditorState.AllowZoomingWhilePanning = true;
                    await NativePointer.WheelAsync(window, end, () => wheels > 1);
                    Require(Math.Abs(editor.ViewportZoom - Math.Pow(2, 1d / 3)) < 0.0001,
                        "Wheel zoom did not resume after enabling AllowZoomingWhilePanning.");
                },
                () => WaitForAsync(() => releases >= 2 && !editor.IsPanning, "Second click finishes toggle panning"));

            editor.ResetViewport(animated: false);
            Require(editor.Focus(FocusState.Programmatic), "Could not focus the editor for camera shortcuts.");
            await NativePointer.PressKeyAsync(window, end, VIRTUAL_KEY.VK_ADD, VIRTUAL_KEY.VK_CONTROL,
                () => Math.Abs(editor.ViewportZoom - Math.Pow(2, 1d / 3)) < 0.0001, "Ctrl+Add zooms in");
            await NativePointer.PressKeyAsync(window, end, VIRTUAL_KEY.VK_SUBTRACT, VIRTUAL_KEY.VK_CONTROL,
                () => Math.Abs(editor.ViewportZoom - 1) < 0.0001, "Ctrl+Subtract zooms out");
            await NativePointer.PressKeyAsync(window, end, VIRTUAL_KEY.VK_HOME, VIRTUAL_KEY.VK_SHIFT,
                () => Math.Abs(editor.ViewportZoom - 120d / 408) < 0.0001, "Shift+Home fits both graph nodes");
            Point center = editor.GetLocationInsideEditor(new Point(100, 60), editor);
            CheckPoint(center, 166, 114, "Shift+Home centers the graph", 0.01);
            await NativePointer.PressKeyAsync(window, end, VIRTUAL_KEY.VK_HOME, null,
                () => editor.ViewportLocation == default && editor.ViewportZoom == 1 && !editor.IsPanning,
                "Home resets location and zoom");
            Console.WriteLine("PASS native toggle panning, wheel permission during pan and keyboard zoom, fit and reset");
        }
        finally
        {
            editor.RemoveHandler(UIElement.PointerReleasedEvent, released);
            editor.RemoveHandler(UIElement.PointerWheelChangedEvent, wheeled);
            EditorState.EnableToggledPanningMode = oldToggle;
            EditorState.AllowZoomingWhilePanning = oldZoomWhilePanning;
            mapping.PanWithMouseWheel = oldWheelPan;
        }
    }
}

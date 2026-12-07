using Microsoft.UI.Input;
using Windows.System;

namespace Nodify.Interactivity;

public partial class EditorGestures
{
    public MinimapGestures Minimap { get; } = new();

    public class MinimapGestures
    {
        public DirectionalNavigationGestures Pan { get; } = new();
        public InputGestureRef DragViewport { get; } = new MouseGesture(PointerUpdateKind.LeftButtonPressed);
        public InputGestureRef ResetViewport { get; } = new KeyGesture(VirtualKey.Home);
        public InputGestureRef CancelAction { get; } = new AnyGesture(
            new MouseGesture(PointerUpdateKind.RightButtonPressed), new KeyGesture(VirtualKey.Escape));
        public InputGestureRef ZoomIn { get; } = new AnyGesture(
            new KeyGesture((VirtualKey)0xbb, VirtualKeyModifiers.Control), new KeyGesture(VirtualKey.Add, VirtualKeyModifiers.Control));
        public InputGestureRef ZoomOut { get; } = new AnyGesture(
            new KeyGesture((VirtualKey)0xbd, VirtualKeyModifiers.Control), new KeyGesture(VirtualKey.Subtract, VirtualKeyModifiers.Control));
        public VirtualKeyModifiers ZoomModifierKey { get; set; }

        public void Apply(MinimapGestures gestures)
        {
            Pan.Apply(gestures.Pan);
            DragViewport.Value = gestures.DragViewport.Value;
            ResetViewport.Value = gestures.ResetViewport.Value;
            CancelAction.Value = gestures.CancelAction.Value;
            ZoomIn.Value = gestures.ZoomIn.Value;
            ZoomOut.Value = gestures.ZoomOut.Value;
            ZoomModifierKey = gestures.ZoomModifierKey;
        }

        public void Unbind()
        {
            Pan.Unbind();
            DragViewport.Unbind();
            ResetViewport.Unbind();
            CancelAction.Unbind();
            ZoomIn.Unbind();
            ZoomOut.Unbind();
        }
    }
}

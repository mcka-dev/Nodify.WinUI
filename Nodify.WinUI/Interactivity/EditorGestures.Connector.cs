using Microsoft.UI.Input;
using Windows.System;

namespace Nodify.Interactivity;

public partial class EditorGestures
{
    public ConnectorGestures Connector { get; } = new();

    public class ConnectorGestures
    {
        public InputGestureRef Disconnect { get; } = new AnyGesture(
            new MouseGesture(PointerUpdateKind.LeftButtonPressed, VirtualKeyModifiers.Menu),
            new KeyGesture(VirtualKey.Delete));
        public InputGestureRef Connect { get; } = new AnyGesture(
            new MouseGesture(PointerUpdateKind.LeftButtonPressed),
            new KeyGesture(VirtualKey.Space));
        public InputGestureRef CancelAction { get; } = new AnyGesture(
            new MouseGesture(PointerUpdateKind.RightButtonPressed),
            new KeyGesture(VirtualKey.Escape));

        public void Apply(ConnectorGestures gestures)
        {
            Disconnect.Value = gestures.Disconnect.Value;
            Connect.Value = gestures.Connect.Value;
            CancelAction.Value = gestures.CancelAction.Value;
        }

        public void Unbind()
        {
            Disconnect.Unbind();
            Connect.Unbind();
            CancelAction.Unbind();
        }
    }
}

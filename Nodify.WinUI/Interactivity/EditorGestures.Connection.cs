using Microsoft.UI.Input;
using Windows.System;

namespace Nodify.Interactivity;

public partial class EditorGestures
{
    public ConnectionGestures Connection { get; } = new();

    public class ConnectionGestures
    {
        public InputGestureRef Split { get; } = new(new DoubleTapGesture());
        public InputGestureRef Disconnect { get; } = new MouseGesture(PointerUpdateKind.LeftButtonPressed, VirtualKeyModifiers.Menu, true);
        public SelectionGestures Selection { get; } = new();

        public void Apply(ConnectionGestures gestures)
        {
            Split.Value = gestures.Split.Value;
            Disconnect.Value = gestures.Disconnect.Value;
            Selection.Apply(gestures.Selection);
        }

        public void Unbind()
        {
            Split.Unbind();
            Disconnect.Unbind();
            Selection.Select.Unbind();
            Selection.Cancel.Unbind();
        }
    }
}

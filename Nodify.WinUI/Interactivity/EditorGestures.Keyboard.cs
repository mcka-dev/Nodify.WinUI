using System.Numerics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace Nodify.Interactivity;

public partial class EditorGestures
{
    public class DirectionalNavigationGestures
    {
        public DirectionalNavigationGestures(VirtualKeyModifiers modifierKeys = VirtualKeyModifiers.None)
            : this(key => new KeyGesture(key, modifierKeys)) { }

        public DirectionalNavigationGestures(VirtualKey triggerKey, VirtualKeyModifiers modifierKeys = VirtualKeyModifiers.None, bool repeated = false)
            : this(key => new KeyComboGesture(triggerKey, key, modifierKeys) { AllowRepeatingComboKey = repeated }) { }

        private DirectionalNavigationGestures(System.Func<VirtualKey, InputGesture> create)
        {
            Up = new(create(VirtualKey.Up));
            Left = new(create(VirtualKey.Left));
            Down = new(create(VirtualKey.Down));
            Right = new(create(VirtualKey.Right));
        }

        public InputGestureRef Up { get; }
        public InputGestureRef Left { get; }
        public InputGestureRef Down { get; }
        public InputGestureRef Right { get; }

        internal VirtualKey? GetTrigger(FocusNavigationDirection direction) => ((direction switch
        {
            FocusNavigationDirection.Up => Up,
            FocusNavigationDirection.Left => Left,
            FocusNavigationDirection.Down => Down,
            FocusNavigationDirection.Right => Right,
            _ => null
        })?.Value as KeyComboGesture)?.TriggerKey;

        public bool TryGetFocusDirection(UIElement target, InputEventArgs input, out FocusNavigationDirection direction)
        {
            // Evaluate each mapping so every combo can observe its trigger press.
            bool up = Up.Matches(target, input);
            bool left = Left.Matches(target, input);
            bool down = Down.Matches(target, input);
            bool right = Right.Matches(target, input);
            direction = up ? FocusNavigationDirection.Up : left ? FocusNavigationDirection.Left :
                down ? FocusNavigationDirection.Down : right ? FocusNavigationDirection.Right : FocusNavigationDirection.None;
            return direction != FocusNavigationDirection.None;
        }

        public bool TryGetNavigationDirection(UIElement target, InputEventArgs input, out Vector2 direction)
        {
            TryGetFocusDirection(target, input, out var focus);
            direction = focus switch
            {
                FocusNavigationDirection.Right => Vector2.UnitX,
                FocusNavigationDirection.Up => Vector2.UnitY,
                FocusNavigationDirection.Left => -Vector2.UnitX,
                FocusNavigationDirection.Down => -Vector2.UnitY,
                _ => Vector2.Zero
            };
            return direction != Vector2.Zero;
        }

        public void Apply(DirectionalNavigationGestures gestures)
        {
            Up.Value = gestures.Up.Value;
            Left.Value = gestures.Left.Value;
            Down.Value = gestures.Down.Value;
            Right.Value = gestures.Right.Value;
        }

        public void Unbind()
        {
            Up.Unbind();
            Left.Unbind();
            Down.Unbind();
            Right.Unbind();
        }
    }

    public partial class NodifyEditorGestures
    {
        public KeyboardGestures Keyboard { get; } = new();
        public InputGestureRef SelectAll { get; } = new KeyGesture(VirtualKey.A, VirtualKeyModifiers.Control);

        public class KeyboardGestures
        {
            public DirectionalNavigationGestures Pan { get; } = new(VirtualKey.Space, repeated: true);
            public DirectionalNavigationGestures DragSelection { get; } = new(VirtualKeyModifiers.Control);
            public DirectionalNavigationGestures NavigateSelection { get; } = new();
            public InputGestureRef ToggleSelected { get; } = new AnyGesture(new KeyGesture(VirtualKey.Space), new KeyGesture(VirtualKey.Enter));
            public InputGestureRef DeselectAll { get; } = new KeyGesture(VirtualKey.Escape);
            public InputGestureRef NextNavigationLayer { get; } = new KeyGesture((VirtualKey)0xdd, VirtualKeyModifiers.Control);
            public InputGestureRef PrevNavigationLayer { get; } = new KeyGesture((VirtualKey)0xdb, VirtualKeyModifiers.Control);

            public void Apply(KeyboardGestures gestures)
            {
                Pan.Apply(gestures.Pan);
                DragSelection.Apply(gestures.DragSelection);
                NavigateSelection.Apply(gestures.NavigateSelection);
                ToggleSelected.Value = gestures.ToggleSelected.Value;
                DeselectAll.Value = gestures.DeselectAll.Value;
                NextNavigationLayer.Value = gestures.NextNavigationLayer.Value;
                PrevNavigationLayer.Value = gestures.PrevNavigationLayer.Value;
            }

            public void Unbind()
            {
                Pan.Unbind();
                DragSelection.Unbind();
                NavigateSelection.Unbind();
                ToggleSelected.Unbind();
                DeselectAll.Unbind();
                NextNavigationLayer.Unbind();
                PrevNavigationLayer.Unbind();
            }
        }
    }
}

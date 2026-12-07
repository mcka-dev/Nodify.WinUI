using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Windows.System;

namespace Nodify.Interactivity;

/// <summary>Maps pointer and keyboard input to editor and item actions.</summary>
public partial class EditorGestures
{
    public static EditorGestures Mappings { get; } = new();

    public ItemContainerGestures ItemContainer { get; } = new();
    public NodifyEditorGestures Editor { get; } = new();
    public GroupingNodeGestures GroupingNode { get; } = new();

    public void Apply(EditorGestures gestures)
    {
        ItemContainer.Apply(gestures.ItemContainer);
        Editor.Apply(gestures.Editor);
        GroupingNode.Apply(gestures.GroupingNode);
        Connector.Apply(gestures.Connector);
        Connection.Apply(gestures.Connection);
        Minimap.Apply(gestures.Minimap);
    }

    public partial class NodifyEditorGestures
    {
        public SelectionGestures Selection { get; } = new();
        public InputGestureRef Pan { get; } = new AnyGesture(new MouseGesture(PointerUpdateKind.RightButtonPressed),
            new MouseGesture(PointerUpdateKind.MiddleButtonPressed));
        public InputGestureRef Cutting { get; } = new MouseGesture(PointerUpdateKind.LeftButtonPressed,
            VirtualKeyModifiers.Menu | VirtualKeyModifiers.Shift, ignoreModifierKeysOnRelease: true);
        public InputGestureRef PushItems { get; } = new MouseGesture(PointerUpdateKind.LeftButtonPressed,
            VirtualKeyModifiers.Control | VirtualKeyModifiers.Shift, ignoreModifierKeysOnRelease: true);
        public InputGestureRef CancelAction { get; } = new AnyGesture(new MouseGesture(PointerUpdateKind.RightButtonPressed),
            new KeyGesture(VirtualKey.Escape));
        public InputGestureRef ZoomIn { get; } = new AnyGesture(new KeyGesture((VirtualKey)0xbb, VirtualKeyModifiers.Control),
            new KeyGesture(VirtualKey.Add, VirtualKeyModifiers.Control));
        public InputGestureRef ZoomOut { get; } = new AnyGesture(new KeyGesture((VirtualKey)0xbd, VirtualKeyModifiers.Control),
            new KeyGesture(VirtualKey.Subtract, VirtualKeyModifiers.Control));
        public InputGestureRef ResetViewport { get; } = new KeyGesture(VirtualKey.Home);
        public InputGestureRef FitToScreen { get; } = new KeyGesture(VirtualKey.Home, VirtualKeyModifiers.Shift);
        public InputGestureRef NextNavigationLayer => Keyboard.NextNavigationLayer;
        public InputGestureRef PrevNavigationLayer => Keyboard.PrevNavigationLayer;

        public bool PanWithMouseWheel { get; set; }
        public VirtualKeyModifiers PanVerticalModifierKey { get; set; }
        public VirtualKeyModifiers PanHorizontalModifierKey { get; set; } = VirtualKeyModifiers.Shift;
        public VirtualKeyModifiers ZoomModifierKey { get; set; }

        public void Apply(NodifyEditorGestures gestures)
        {
            Selection.Apply(gestures.Selection);
            Pan.Value = gestures.Pan.Value;
            Cutting.Value = gestures.Cutting.Value;
            PushItems.Value = gestures.PushItems.Value;
            CancelAction.Value = gestures.CancelAction.Value;
            ZoomIn.Value = gestures.ZoomIn.Value;
            ZoomOut.Value = gestures.ZoomOut.Value;
            ResetViewport.Value = gestures.ResetViewport.Value;
            FitToScreen.Value = gestures.FitToScreen.Value;
            Keyboard.Apply(gestures.Keyboard);
            SelectAll.Value = gestures.SelectAll.Value;
            PanWithMouseWheel = gestures.PanWithMouseWheel;
            PanVerticalModifierKey = gestures.PanVerticalModifierKey;
            PanHorizontalModifierKey = gestures.PanHorizontalModifierKey;
            ZoomModifierKey = gestures.ZoomModifierKey;
        }
    }

    public class ItemContainerGestures
    {
        private readonly MultiGesture _defaultDrag;

        public SelectionGestures Selection { get; } = new();
        public InputGestureRef Drag { get; }
        public InputGestureRef CancelAction { get; } = new AnyGesture(
            new MouseGesture(PointerUpdateKind.RightButtonPressed), new KeyGesture(VirtualKey.Escape));

        public ItemContainerGestures()
        {
            _defaultDrag = new AnyGesture(Selection.Replace, Selection.Remove, Selection.Append, Selection.Invert);
            Drag = new InputGestureRef(_defaultDrag);
        }

        public void Apply(ItemContainerGestures gestures)
        {
            Selection.Apply(gestures.Selection);
            Drag.Value = ReferenceEquals(gestures.Drag.Value, gestures._defaultDrag) ? _defaultDrag : gestures.Drag.Value;
            CancelAction.Value = gestures.CancelAction.Value;
        }
    }

    public class GroupingNodeGestures
    {
        public VirtualKeyModifiers SwitchMovementMode { get; set; } = VirtualKeyModifiers.Shift;
        public InputGestureRef ToggleContentSelection { get; } = new AnyGesture(
            new KeyGesture(VirtualKey.Space, VirtualKeyModifiers.Control), new KeyGesture(VirtualKey.Enter, VirtualKeyModifiers.Control));

        public void Apply(GroupingNodeGestures gestures)
        {
            SwitchMovementMode = gestures.SwitchMovementMode;
            ToggleContentSelection.Value = gestures.ToggleContentSelection.Value;
        }

        public void Unbind() => ToggleContentSelection.Unbind();
    }

    public class SelectionGestures
    {
        private readonly MultiGesture _defaultSelect;
        public InputGestureRef Replace { get; } = new(new MouseGesture(PointerUpdateKind.LeftButtonPressed));
        public InputGestureRef Remove { get; } = new(new MouseGesture(PointerUpdateKind.LeftButtonPressed, VirtualKeyModifiers.Menu, true));
        public InputGestureRef Append { get; } = new(new MouseGesture(PointerUpdateKind.LeftButtonPressed, VirtualKeyModifiers.Shift, true));
        public InputGestureRef Invert { get; } = new(new MouseGesture(PointerUpdateKind.LeftButtonPressed, VirtualKeyModifiers.Control, true));
        public InputGestureRef Cancel { get; } = new KeyGesture(VirtualKey.Escape);
        public InputGestureRef Select { get; }

        public SelectionGestures()
        {
            _defaultSelect = new AnyGesture(Replace, Remove, Append, Invert);
            Select = new InputGestureRef(_defaultSelect);
        }

        public SelectionType? Match(UIElement target, InputEventArgs input)
        {
            if (Append.Matches(target, input))
                return SelectionType.Append;
            if (Invert.Matches(target, input))
                return SelectionType.Invert;
            if (Remove.Matches(target, input))
                return SelectionType.Remove;
            return Replace.Matches(target, input) ? SelectionType.Replace : null;
        }

        public void Apply(SelectionGestures gestures)
        {
            Replace.Value = gestures.Replace.Value;
            Remove.Value = gestures.Remove.Value;
            Append.Value = gestures.Append.Value;
            Invert.Value = gestures.Invert.Value;
            Cancel.Value = gestures.Cancel.Value;
            // The default composite references the destination slots so later remapping remains live.
            if (!ReferenceEquals(gestures.Select.Value, gestures._defaultSelect))
                Select.Value = gestures.Select.Value;
            else
                Select.Value = _defaultSelect;
        }
    }
}

using MouseGesture = Nodify.Interactivity.MouseGesture;
using Nodify.Interactivity;
using R3;

namespace Nodify.Workflow.Settings
{
    internal class GestureSelectorViewModel(InputGestureRef gestureRef)
    {
        public InputGestureRef GestureRef { get; } = gestureRef;
    }

    internal class KeyGestureSelectorViewModel : GestureSelectorViewModel
    {
        private bool _updating;
        private readonly bool _allowRepeatingCombo;
        public BindableReactiveProperty<ModifierKeys> Modifier { get; } = new();
        public BindableReactiveProperty<SystemKey> Key { get; } = new();
        public BindableReactiveProperty<SystemKey> ComboTriggerKey { get; } = new();

        public KeyGestureSelectorViewModel(InputGestureRef gestureRef) : base(gestureRef)
        {
            Key.Value = gestureRef.Value switch
            {
                MultiGesture multiGesture => multiGesture.Gestures.OfType<KeyGesture>().FirstOrDefault()?.Key ?? SystemKey.None,
                KeyGesture keyGesture => keyGesture.Key,
                _ => SystemKey.None
            };

            Modifier.Value = gestureRef.Value switch
            {
                MultiGesture multiGesture => multiGesture.Gestures.OfType<KeyGesture>().FirstOrDefault()?.Modifiers ?? ModifierKeys.None,
                KeyGesture keyGesture => keyGesture.Modifiers,
                _ => ModifierKeys.None
            };

            ComboTriggerKey.Value = gestureRef.Value is KeyComboGesture comboGesture ? comboGesture.TriggerKey : SystemKey.None;
            _allowRepeatingCombo = gestureRef.Value is KeyComboGesture { AllowRepeatingComboKey: true };

            Key.Skip(1).Subscribe(_ => Apply());
            Modifier.Skip(1).Subscribe(_ => Apply());
            ComboTriggerKey.Skip(1).Subscribe(_ => Apply());
        }

        public void SetShortcut(SystemKey key, ModifierKeys modifiers)
        {
            _updating = true;
            try
            {
                Key.Value = key;
                Modifier.Value = modifiers;
            }
            finally
            {
                _updating = false;
            }
            Apply();
        }

        private void Apply()
        {
            if (_updating)
                return;
            if (Key.Value == SystemKey.None)
                GestureRef.Unbind();
            else
                GestureRef.Value = ComboTriggerKey.Value == SystemKey.None
                    ? new KeyGesture(Key.Value, Modifier.Value)
                    : new KeyComboGesture(ComboTriggerKey.Value, Key.Value, Modifier.Value) { AllowRepeatingComboKey = _allowRepeatingCombo };
        }
    }

    internal class MouseActionViewModel(MouseAction action)
    {
        public MouseAction Action { get; } = action;

        public string Name => Action switch
        {
            MouseAction.LeftClick => "Left Click",
            MouseAction.RightClick => "Right Click",
            MouseAction.MiddleClick => "Middle Click",
            _ => Action.ToString()
        };
    }

    internal class MouseGestureSelectorViewModel : GestureSelectorViewModel
    {
        public BindableReactiveProperty<ModifierKeys> Modifier { get; } = new();

        public BindableReactiveProperty<SystemKey> Key { get; } = new();
        public BindableReactiveProperty<MouseAction> Button { get; } = new();
        private readonly bool _ignoreModifierKeysOnRelease;

        public MouseAction SelectedMouseAction
        {
            get => Button.Value;
            set => Button.Value = value;
        }

        public static MouseActionViewModel[] AvailableOptions { get; } =
        [
            new MouseActionViewModel(MouseAction.LeftClick),
            new MouseActionViewModel(MouseAction.RightClick),
            new MouseActionViewModel(MouseAction.MiddleClick),
        ];

        public MouseGestureSelectorViewModel(InputGestureRef gestureRef) : base(gestureRef)
        {
            var mouse = gestureRef.Value switch
            {
                MouseGesture gesture => gesture,
                MultiGesture multi => multi.Gestures.OfType<MouseGesture>().FirstOrDefault(),
                _ => null
            };
            Key.Value = mouse?.Key ?? SystemKey.None;
            _ignoreModifierKeysOnRelease = mouse?.IgnoreModifierKeysOnRelease == true;
            var native = gestureRef.Value as System.Windows.Input.MouseGesture;
            Modifier.Value = mouse?.Modifiers ?? native?.Modifiers ?? ModifierKeys.None;
            Button.Value = mouse?.MouseAction ?? native?.MouseAction ?? MouseAction.None;
            Button.Skip(1).Subscribe(_ => Apply());
            Key.Skip(1).Subscribe(_ => Apply());
            Modifier.Skip(1).Subscribe(_ => Apply());
        }

        private void Apply() => GestureRef.Value = new MouseGesture(Button.Value, Modifier.Value, Key.Value)
        {
            IgnoreModifierKeysOnRelease = _ignoreModifierKeysOnRelease
        };
    }
}

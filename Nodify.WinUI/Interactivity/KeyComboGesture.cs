using System.Runtime.CompilerServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace Nodify.Interactivity;

/// <summary>Matches a key press after the trigger key is pressed on the same target.</summary>
public class KeyComboGesture(VirtualKey triggerKey, VirtualKey comboKey, VirtualKeyModifiers modifiers = VirtualKeyModifiers.None,
    string displayString = "") : KeyGesture(comboKey, modifiers, displayString)
{
    private readonly ConditionalWeakTable<UIElement, ComboState> _states = new();

    public VirtualKey TriggerKey { get; set; } = triggerKey;
    public bool AllowRepeatingComboKey { get; set; }

    public override bool Matches(UIElement targetElement, InputEventArgs inputEventArgs)
    {
        if (inputEventArgs.Kind != InputEventKind.KeyDown || inputEventArgs.KeyArgs is not { } args)
            return false;

        if (args.OriginalKey == TriggerKey && !args.KeyStatus.WasKeyDown)
        {
            if (_states.TryGetValue(targetElement, out var previous))
                previous.Detach();
            _states.Add(targetElement, new ComboState(this, targetElement));
        }

        if (!_states.TryGetValue(targetElement, out var state) || !KeyboardState.IsDown(state.Trigger) ||
            !base.Matches(targetElement, inputEventArgs) || (state.Performed && !AllowRepeatingComboKey))
            return false;

        state.Performed = true;
        return true;
    }

    private sealed class ComboState
    {
        private readonly KeyComboGesture _gesture;
        private readonly UIElement _target;
        private readonly KeyEventHandler _onKeyUp;

        public ComboState(KeyComboGesture gesture, UIElement target)
        {
            _gesture = gesture;
            _target = target;
            Trigger = gesture.TriggerKey;
            _onKeyUp = OnKeyUp;
            target.AddHandler(UIElement.KeyUpEvent, _onKeyUp, handledEventsToo: true);
            target.LostFocus += OnLostFocus;
            if (target is FrameworkElement element)
                element.Unloaded += OnLostFocus;
        }

        public VirtualKey Trigger { get; }
        public bool Performed { get; set; }

        private void OnKeyUp(object sender, KeyRoutedEventArgs args)
        {
            if (args.OriginalKey != Trigger)
                return;
            if (Performed)
                args.Handled = true;
            Detach();
        }

        private void OnLostFocus(object sender, RoutedEventArgs args) => Detach();

        public void Detach()
        {
            _target.RemoveHandler(UIElement.KeyUpEvent, _onKeyUp);
            _target.LostFocus -= OnLostFocus;
            if (_target is FrameworkElement element)
                element.Unloaded -= OnLostFocus;
            _gesture._states.Remove(_target);
        }
    }
}

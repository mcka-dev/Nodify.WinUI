using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Nodify.Interactivity;
using Nodify.Workflow.Settings;
using Windows.System;

namespace Nodify.Workflow.WinUI;

public sealed class ShortcutButton : Button
{
    private bool _recording;

    public ShortcutButton()
    {
        Command = new RelayCommand(() =>
        {
            _recording = true;
            Content = "Press a shortcut";
            Focus(FocusState.Programmatic);
        });
        DataContextChanged += (_, _) => EndRecording();
        LostFocus += (_, _) => EndRecording();
    }

    protected override void OnKeyDown(KeyRoutedEventArgs args)
    {
        if (!_recording || DataContext is not KeyGestureSelectorViewModel binding)
        {
            base.OnKeyDown(args);
            return;
        }

        args.Handled = true;
        if (args.KeyStatus.WasKeyDown || args.OriginalKey is VirtualKey.Control or VirtualKey.LeftControl or VirtualKey.RightControl
            or VirtualKey.Shift or VirtualKey.LeftShift or VirtualKey.RightShift or VirtualKey.Menu
            or VirtualKey.LeftMenu or VirtualKey.RightMenu or VirtualKey.LeftWindows or VirtualKey.RightWindows)
            return;
        if (args.OriginalKey != VirtualKey.Escape)
            binding.SetShortcut(args.OriginalKey, new InputEventArgs(InputEventKind.KeyDown, args).KeyModifiers);
        EndRecording();
    }

    private void EndRecording()
    {
        _recording = false;
        if (DataContext is not KeyGestureSelectorViewModel binding)
            return;
        var key = binding.Key.Value;
        var modifiers = binding.Modifier.Value;
        var trigger = binding.ComboTriggerKey.Value;
        string prefix = modifiers == VirtualKeyModifiers.None ? string.Empty : $"{modifiers} + ";
        if (trigger != VirtualKey.None)
            prefix = $"{trigger}, {prefix}";
        Content = key == VirtualKey.None ? "Unassigned" : $"{prefix}{key}";
    }
}

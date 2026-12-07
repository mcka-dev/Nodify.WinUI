using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Nodify.Events;
using Windows.System;

namespace Nodify.Playground.WinUI;

public sealed partial class PlaygroundWorkspace : UserControl
{
    private readonly FrameRateMonitor _frameRate;

    public PlaygroundViewModel Model { get; } = new();
    public PlaygroundEditor GraphEditor => Editor;

    public PlaygroundWorkspace()
    {
        InitializeComponent();
        Editor.Settings = Model;
        _frameRate = new FrameRateMonitor(Model.UpdateFrameRate);
        Loaded += (_, _) => _frameRate.SetEnabled(Model.ShowFrameRate);
        Unloaded += (_, _) => _frameRate.SetEnabled(false);
        Model.PropertyChanged += (_, args) =>
        {
            switch (args.PropertyName)
            {
                case nameof(Model.ConnectionStyle):
                    UpdateConnectionTemplate();
                    break;
                case nameof(Model.AlternateNodeTemplate):
                    Editor.ApplyNodeTemplates((DataTemplateSelector)Resources[
                        Model.AlternateNodeTemplate ? "AccentNodeTemplates" : "NodeTemplates"]);
                    break;
                case nameof(Model.StickyConnections):
                case nameof(Model.SnapRetarget):
                    Editor.CancelRetarget();
                    break;
                case nameof(Model.ShowFrameRate):
                    _frameRate.SetEnabled(IsLoaded && Model.ShowFrameRate);
                    break;
                case nameof(Model.Graph):
                    Editor.CancelRetarget();
                    Editor.ViewportLocation = default;
                    Editor.ViewportZoom = 1;
                    break;
            }
        };
        UpdateConnectionTemplate();
        AddShortcut(VirtualKey.Delete, VirtualKeyModifiers.None, Model.DeleteSelectionCommand);
        AddShortcut(VirtualKey.G, VirtualKeyModifiers.Control, Model.CommentSelectionCommand);
    }

    private void UpdateConnectionTemplate()
    {
        Editor.ConnectionTemplate = (DataTemplate)Resources[Model.ConnectionStyle switch
        {
            1 => "StraightTemplate",
            2 => "CircuitTemplate",
            3 => "StepTemplate",
            _ => "CurveTemplate"
        }];
    }

    private void OnMinimapZoom(object? sender, ZoomEventArgs args) => Editor.ZoomAtPosition(args.Zoom, args.Location);

    private void AddShortcut(VirtualKey key, VirtualKeyModifiers modifiers, IRelayCommand command)
    {
        var shortcut = new KeyboardAccelerator { Key = key, Modifiers = modifiers, ScopeOwner = Editor };
        shortcut.Invoked += (_, args) =>
        {
            if (!args.Handled && command.CanExecute(null))
            {
                command.Execute(null);
                args.Handled = true;
            }
        };
        Editor.KeyboardAccelerators.Add(shortcut);
    }
}

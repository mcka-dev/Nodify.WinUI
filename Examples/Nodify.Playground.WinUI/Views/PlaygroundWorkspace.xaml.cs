using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Nodify.Events;
using Nodify.Interactivity;
using Nodify.Samples.WinUI;
using Windows.System;

namespace Nodify.Playground.WinUI;

public sealed partial class PlaygroundWorkspace : UserControl
{
    private readonly FrameRateMonitor _frameRate;
    private readonly GraphGrid _grid;

    public PlaygroundViewModel Model { get; } = new();
    public PlaygroundEditor GraphEditor => Editor;
    public IRelayCommand BringNodeIntoViewCommand { get; }

    public PlaygroundWorkspace()
    {
        BringNodeIntoViewCommand = new RelayCommand(() =>
        {
            var nodes = Model.Graph.Nodes;
            if (nodes.Count > 0)
                GraphEditor.BringIntoView(nodes[Random.Shared.Next(nodes.Count)].Location);
        });
        InitializeComponent();
        Editor.Settings = Model;
        _frameRate = new FrameRateMonitor(Model.UpdateFrameRate);
        _grid = new GraphGrid(GridLayer, FineGrid, CoarseGrid);
        GraphHost.SizeChanged += (_, _) => UpdateViewport();
        Editor.ViewportUpdated += (_, _) => UpdateViewport();
        Editor.ActiveNavigationLayerChanged += layer => LayerText.Text = layer == KeyboardNavigationLayerId.Nodes ? "Nodes" :
            layer == KeyboardNavigationLayerId.Connections ? "Connections" :
            layer == KeyboardNavigationLayerId.Decorators ? "Decorators" : "Custom";
        Model.EditorSettings.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(PlaygroundEditorSettings.GridCellSize))
                UpdateViewport();
        };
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
                case nameof(Model.ShowGridLines):
                    UpdateViewport();
                    break;
                case nameof(Model.IsLoading) when Model.IsLoading:
                case nameof(Model.Graph):
                    Editor.CancelConnectionGestures();
                    break;
            }
        };
        UpdateConnectionTemplate();
        AddShortcut(VirtualKey.Delete, VirtualKeyModifiers.None, Model.DeleteSelectionCommand);
        AddShortcut(VirtualKey.C, VirtualKeyModifiers.None, Model.CommentSelectionCommand);
        AddShortcut(VirtualKey.G, VirtualKeyModifiers.Control, Model.CommentSelectionCommand);
    }

    private void UpdateViewport()
    {
        if (Model.ShowGridLines)
        {
            _grid.Update(Editor.ViewportLocation, new Size(GraphHost.ActualWidth, GraphHost.ActualHeight),
                Editor.ViewportZoom, Model.EditorSettings.GridCellSize);
        }
        Model.EditorSettings.UpdateViewport(Editor.ViewportLocation, Editor.ViewportSize, Editor.ViewportZoom);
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

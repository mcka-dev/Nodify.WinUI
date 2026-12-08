using CommunityToolkit.Mvvm.Input;
using DispatcherQueueTimer = Microsoft.UI.Dispatching.DispatcherQueueTimer;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Nodify.Events;
using Nodify.Shapes.Canvas;
using Windows.Foundation;
using Windows.System;

namespace Nodify.Shapes.WinUI;

public sealed partial class ShapesWorkspace : UserControl
{
    private readonly DispatcherQueueTimer _cursorTimer;
    private readonly DispatcherQueueTimer _targetTimer;
    private readonly ShapesDotGrid _grid;
    private readonly Dictionary<UserCursorViewModel, Point> _targets = new();
    public CanvasViewModel Model { get; } = new();

    public ShapesWorkspace()
    {
        InitializeComponent();
        Editor.Model = Model;
        _grid = new ShapesDotGrid(GridLayer, GridDots);
        Editor.SizeChanged += (_, args) => UpdateGrid(args.NewSize);
        Editor.ViewportUpdated += (_, args) =>
        {
            if (!ReferenceEquals(args.Source, Editor))
                return;

            UpdateGrid(new Size(Editor.ActualWidth, Editor.ActualHeight));
            Model.ShapeToolbar.UpdateViewport(Editor.ViewportLocation.Y, Editor.ViewportZoom);
        };
        _cursorTimer = DispatcherQueue.CreateTimer();
        _cursorTimer.Interval = TimeSpan.FromSeconds(1d / 60d);
        _cursorTimer.Tick += UpdateCursors;
        _targetTimer = DispatcherQueue.CreateTimer();
        _targetTimer.Interval = TimeSpan.FromSeconds(3);
        _targetTimer.Tick += ChangeTargets;
        Loaded += (_, _) =>
        {
            ChangeTargets(_targetTimer, null!);
            _targetTimer.Start();
            _cursorTimer.Start();
        };
        Unloaded += (_, _) =>
        {
            _targetTimer.Stop();
            _cursorTimer.Stop();
        };
        Model.CanvasToolbar.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(CanvasToolbarViewModel.Gestures))
                Editor.UpdateDrawingTool(Model.CanvasToolbar.SelectedTool);
        };
        AddShortcut(VirtualKey.Z, VirtualKeyModifiers.Control, Model.UndoCommand);
        AddShortcut(VirtualKey.Y, VirtualKeyModifiers.Control, Model.RedoCommand);
        AddShortcut(VirtualKey.Z, VirtualKeyModifiers.Control | VirtualKeyModifiers.Shift, Model.RedoCommand);
        AddShortcut(VirtualKey.Delete, VirtualKeyModifiers.None, Model.DeleteSelectionCommand);
    }

    public ShapesEditor GraphEditor => Editor;

    private void UpdateGrid(Size size) => _grid.Update(Editor.ViewportLocation, size, Editor.ViewportZoom);

    private void OnItemsMoved(object? sender, ItemsMovedEventArgs args) => Model.RecordMove(args.Items, args.Offset);

    private void OnMapZoom(object? sender, ZoomEventArgs args) => Editor.ZoomAtPosition(args.Zoom, args.Location);

    private void OnMapResize(object sender, DragDeltaEventArgs args)
    {
        MapFrame.Width = Math.Max(MapFrame.MinWidth, MapFrame.Width - args.HorizontalChange);
        MapFrame.Height = Math.Max(MapFrame.MinHeight, MapFrame.Height + args.VerticalChange);
    }

    private void ChangeTargets(DispatcherQueueTimer sender, object args)
    {
        _targets.Clear();
        var mouse = Editor.MouseLocation;
        foreach (var cursor in Model.Cursors)
            _targets.Add(cursor, new Point(mouse.X + Random.Shared.Next(-1500, 1500),
                mouse.Y + Random.Shared.Next(-1000, 1000)));
    }

    private void UpdateCursors(DispatcherQueueTimer sender, object args)
    {
        foreach (var cursor in Model.Cursors)
        {
            if (_targets.TryGetValue(cursor, out var target))
            {
                var point = cursor.Location;
                cursor.Location = new Point(point.X + (target.X - point.X) * 0.015,
                    point.Y + (target.Y - point.Y) * 0.015);
            }
        }
    }

    private void AddShortcut(VirtualKey key, VirtualKeyModifiers modifiers, IRelayCommand command)
    {
        var shortcut = new KeyboardAccelerator { Key = key, Modifiers = modifiers, ScopeOwner = Editor };
        shortcut.Invoked += (_, args) =>
        {
            if (command.CanExecute(null))
            {
                command.Execute(null);
                args.Handled = true;
            }
        };
        Editor.KeyboardAccelerators.Add(shortcut);
    }
}

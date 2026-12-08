using System.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Nodify.Events;
using Nodify.Samples.WinUI;
using Windows.Foundation;
using Windows.System;

namespace Nodify.Calculator.WinUI;

public sealed partial class CalculatorGraph : UserControl
{
    private readonly MenuFlyout _canvasMenu;
    private readonly GraphGrid _grid;
    private OperationsMenuViewModel? _menu;
    private (uint Id, Point Position, Point Viewport)? _menuPress;
    private (uint Id, FrameworkElement Source, OperationInfoViewModel Operation, Point Start)? _paletteDrag;

    public static readonly DependencyProperty CalculatorProperty = DependencyProperty.Register(
        nameof(Calculator), typeof(CalculatorViewModel), typeof(CalculatorGraph),
        new PropertyMetadata(null, OnCalculatorChanged));

    public static readonly DependencyProperty EditorModelProperty = DependencyProperty.Register(
        nameof(EditorModel), typeof(EditorViewModel), typeof(CalculatorGraph), new PropertyMetadata(null));

    public CalculatorGraph()
    {
        InitializeComponent();
        _canvasMenu = (MenuFlyout)Resources["CanvasOperationsMenu"];
        _grid = new GraphGrid(GridLayer, FineGrid, CoarseGrid);
        GraphCanvas.SizeChanged += (_, _) => UpdateGrid();
        Editor.ViewportUpdated += (_, args) =>
        {
            if (ReferenceEquals(args.Source, Editor))
                UpdateGrid();
        };
        Loaded += (_, _) => ObserveMenu();
        Unloaded += (_, _) =>
        {
            ClearPaletteDrag();
            StopObservingMenu();
        };
        _canvasMenu.Closed += (_, _) => _menu?.Close();
        Connector.AddPendingConnectionCompletedHandler(Editor, OnConnectionCompleted);
        Editor.AddHandler(PointerPressedEvent, new PointerEventHandler(OnCanvasPressed), true);
        Editor.AddHandler(PointerReleasedEvent, new PointerEventHandler(OnCanvasReleased), true);

        AddShortcut(VirtualKey.Z, VirtualKeyModifiers.Control, () => Calculator?.UndoCommand);
        AddShortcut(VirtualKey.Y, VirtualKeyModifiers.Control, () => Calculator?.RedoCommand);
        AddShortcut(VirtualKey.Delete, VirtualKeyModifiers.None, () => Calculator?.DeleteSelectionCommand);
        AddShortcut(VirtualKey.C, VirtualKeyModifiers.None, () => Calculator?.GroupSelectionCommand);
    }

    public CalculatorViewModel? Calculator
    {
        get => (CalculatorViewModel?)GetValue(CalculatorProperty);
        set => SetValue(CalculatorProperty, value);
    }

    public EditorViewModel? EditorModel
    {
        get => (EditorViewModel?)GetValue(EditorModelProperty);
        set => SetValue(EditorModelProperty, value);
    }

    public NodifyEditor GraphEditor => Editor;

    private void UpdateGrid() => _grid.Update(Editor.ViewportLocation,
        new Size(GraphCanvas.ActualWidth, GraphCanvas.ActualHeight), Editor.ViewportZoom, Editor.GridCellSize);

    private static void OnCalculatorChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var view = (CalculatorGraph)sender;
        if (view.IsLoaded)
            view.ObserveMenu();
    }

    private void ObserveMenu()
    {
        StopObservingMenu();
        _menu = Calculator?.OperationsMenu;
        if (_menu == null)
            return;
        _menuPress = null;

        _canvasMenu.Items.Clear();
        foreach (var operation in _menu.AvailableOperations)
        {
            _canvasMenu.Items.Add(new MenuFlyoutItem
            {
                Text = operation.Title ?? string.Empty,
                Command = _menu.CreateOperationCommand,
                CommandParameter = operation
            });
        }
        _menu.PropertyChanged += OnMenuChanged;
    }

    private void StopObservingMenu()
    {
        if (_menu == null)
            return;
        _menu.PropertyChanged -= OnMenuChanged;
        _menu.Close();
        _menu = null;
        _canvasMenu.Hide();
    }

    private static void CreateAt(OperationsMenuViewModel menu, Point graphLocation, OperationInfoViewModel operation)
    {
        menu.Close();
        menu.Location = graphLocation;
        menu.CreateOperationCommand.Execute(operation);
    }

    private void OnMenuChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName != nameof(OperationsMenuViewModel.IsVisible) || _menu == null)
            return;
        if (!_menu.IsVisible)
        {
            _canvasMenu.Hide();
            return;
        }

        var menu = _menu;
        // Pending connection completion dispatches while the editor is releasing its pointer capture.
        DispatcherQueue.TryEnqueue(() =>
        {
            if (!ReferenceEquals(_menu, menu) || !menu.IsVisible || !Editor.IsLoaded)
                return;

            var origin = Editor.ViewportLocation;
            var target = menu.Location;
            _canvasMenu.ShowAt(Editor, new FlyoutShowOptions
            {
                Position = new Point((target.X - origin.X) * Editor.ViewportZoom, (target.Y - origin.Y) * Editor.ViewportZoom)
            });
        });
    }

    private void OnContextRequested(UIElement sender, ContextRequestedEventArgs args)
    {
        if (_menu == null || args.TryGetPosition(Editor, out _) || !BelongsToEditor(args.OriginalSource))
            return;

        if (_menu.IsVisible)
            _menu.Close();
        else
            _menu.OpenAt(new Point(Editor.ViewportLocation.X + Editor.ViewportSize.Width / 3,
                Editor.ViewportLocation.Y + Editor.ViewportSize.Height / 3));
        args.Handled = true;
    }

    private void OnGraphRightTapped(object sender, RightTappedRoutedEventArgs args)
    {
        if (_menu == null || args.Handled || args.PointerDeviceType == PointerDeviceType.Mouse ||
            !BelongsToEditor(args.OriginalSource))
            return;
        _menu.OpenAt(Editor.GetLocationInsideEditor(args.GetPosition(Editor), Editor));
        args.Handled = true;
    }

    private void OnCanvasPressed(object sender, PointerRoutedEventArgs args)
    {
        var point = args.GetCurrentPoint(Editor);
        if (point.Properties.PointerUpdateKind == PointerUpdateKind.RightButtonPressed && BelongsToEditor(args.OriginalSource))
            _menuPress = (args.Pointer.PointerId, point.Position, Editor.ViewportLocation);
    }

    private void OnCanvasReleased(object sender, PointerRoutedEventArgs args)
    {
        if (_menuPress is not { } press || press.Id != args.Pointer.PointerId)
            return;

        var point = args.GetCurrentPoint(Editor);
        if (point.Properties.PointerUpdateKind != PointerUpdateKind.RightButtonReleased)
            return;

        _menuPress = null;
        if (press.Viewport != Editor.ViewportLocation ||
            Math.Abs(point.Position.X - press.Position.X) > 4 || Math.Abs(point.Position.Y - press.Position.Y) > 4)
            return;

        // The editor captures the right button for panning before WinUI classifies the gesture as RightTapped.
        _menu?.OpenAt(Editor.GetLocationInsideEditor(point.Position, Editor));
    }

    private bool BelongsToEditor(object source)
    {
        for (var element = source as DependencyObject; element != null; element = VisualTreeHelper.GetParent(element))
        {
            if (element is NodifyEditor editor)
                return ReferenceEquals(editor, Editor);
        }
        return false;
    }

    private void OnConnectionCompleted(object? sender, PendingConnectionEventArgs args)
    {
        if (args.Canceled && ReferenceEquals(args.Source?.Editor, Editor))
            Calculator?.CancelConnection();
    }

    public static IReadOnlyList<string> PaletteOutput { get; } = new[] { "Output" };

    private void OnPalettePressed(object sender, PointerRoutedEventArgs args)
    {
        if (_paletteDrag != null ||
            sender is not FrameworkElement { DataContext: OperationInfoViewModel operation } source ||
            args.GetCurrentPoint(this).Properties.PointerUpdateKind != PointerUpdateKind.LeftButtonPressed ||
            !source.CapturePointer(args.Pointer))
            return;

        _paletteDrag = (args.Pointer.PointerId, source, operation, args.GetCurrentPoint(this).Position);
        args.Handled = true;
    }

    private void OnPaletteMoved(object sender, PointerRoutedEventArgs args)
    {
        if (_paletteDrag is { } drag && drag.Id == args.Pointer.PointerId &&
            HasMoved(drag.Start, args.GetCurrentPoint(this).Position))
            drag.Source.Opacity = 0.65;
    }

    private void OnPaletteReleased(object sender, PointerRoutedEventArgs args)
    {
        if (_paletteDrag is not { } drag || drag.Id != args.Pointer.PointerId ||
            args.GetCurrentPoint(this).Properties.PointerUpdateKind != PointerUpdateKind.LeftButtonReleased)
            return;

        ClearPaletteDrag();
        drag.Source.ReleasePointerCapture(args.Pointer);
        args.Handled = true;

        var point = args.GetCurrentPoint(Editor).Position;
        if (Calculator?.OperationsMenu is { } menu &&
            HasMoved(drag.Start, args.GetCurrentPoint(this).Position) &&
            new Rect(default, Editor.RenderSize).Contains(point) &&
            !new Rect(default, Palette.RenderSize).Contains(args.GetCurrentPoint(Palette).Position))
            CreateAt(menu, Editor.GetLocationInsideEditor(point, Editor), drag.Operation);
    }

    private void OnPaletteCaptureLost(object sender, PointerRoutedEventArgs args)
    {
        if (_paletteDrag?.Id == args.Pointer.PointerId)
            ClearPaletteDrag();
    }

    private void ClearPaletteDrag()
    {
        if (_paletteDrag is not { } drag)
            return;

        _paletteDrag = null;
        drag.Source.Opacity = 1;
    }

    private static bool HasMoved(Point start, Point end) =>
        Math.Abs(start.X - end.X) > 4 || Math.Abs(start.Y - end.Y) > 4;

    private void OnOperationSizeChanged(object sender, SizeChangedEventArgs args)
    {
        if (sender is FrameworkElement { DataContext: OperationViewModel operation })
            operation.Size = args.NewSize;
    }

    private void OnOpenCalculator(object sender, DoubleTappedRoutedEventArgs args)
    {
        if (sender is not Node { DataContext: CalculatorOperationViewModel operation })
            return;

        for (DependencyObject? parent = this; parent != null; parent = VisualTreeHelper.GetParent(parent))
        {
            if (parent is CalculatorGraph { EditorModel: { } editor })
            {
                args.Handled = true;
                editor.OpenCalculatorCommand.Execute(operation.InnerCalculator);
                break;
            }
        }
    }

    private void AddShortcut(VirtualKey key, VirtualKeyModifiers modifiers, Func<IRelayCommand?> getCommand)
    {
        var accelerator = new KeyboardAccelerator { Key = key, Modifiers = modifiers, ScopeOwner = Editor };
        accelerator.Invoked += (_, args) =>
        {
            var focused = FocusManager.GetFocusedElement(Editor.XamlRoot);
            if (focused is TextBox || focused == null || !BelongsToEditor(focused))
                return;

            if (key == VirtualKey.Delete && Editor.SelectedConnection is ConnectionViewModel connection &&
                Calculator?.RemoveConnectionCommand is { } remove &&
                remove.CanExecute(connection))
            {
                remove.Execute(connection);
                args.Handled = true;
                return;
            }

            var command = getCommand();
            if (command?.CanExecute(null) == true)
            {
                command.Execute(null);
                args.Handled = true;
            }
        };
        Editor.KeyboardAccelerators.Add(accelerator);
    }
}

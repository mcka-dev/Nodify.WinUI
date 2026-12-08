using System.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Nodify.Shapes.Canvas;
using Windows.Foundation;
using Windows.System;

namespace Nodify.Shapes.WinUI;

public sealed partial class ShapeTile : UserControl
{
    private ShapeViewModel? _observedShape;
    private ItemContainer? _container;
    private long _previewToken;
    private (ShapeViewModel Shape, Rect Before, double X, double Y)? _resize;
    private bool _portLayoutChanged = true;

    public static readonly DependencyProperty ShapeProperty = DependencyProperty.Register(
        nameof(Shape), typeof(ShapeViewModel), typeof(ShapeTile),
        new PropertyMetadata(null, (sender, _) => ((ShapeTile)sender).ObserveShape()));

    public ShapeTile()
    {
        InitializeComponent();
        AddHandle("Resize top left", HorizontalAlignment.Left, VerticalAlignment.Top);
        AddHandle("Resize top right", HorizontalAlignment.Right, VerticalAlignment.Top);
        AddHandle("Resize bottom left", HorizontalAlignment.Left, VerticalAlignment.Bottom);
        AddHandle("Resize bottom right", HorizontalAlignment.Right, VerticalAlignment.Bottom);
        Loaded += (_, _) =>
        {
            for (DependencyObject? parent = this; parent != null; parent = VisualTreeHelper.GetParent(parent))
            {
                if (parent is not ItemContainer container)
                    continue;

                _container = container;
                _previewToken = container.RegisterPropertyChangedCallback(ItemContainer.IsPreviewingSelectionProperty,
                    (_, _) => UpdateEditState());
                break;
            }
            ObserveShape();
        };
        Unloaded += (_, _) =>
        {
            _container?.UnregisterPropertyChangedCallback(ItemContainer.IsPreviewingSelectionProperty, _previewToken);
            _container = null;
            StopObserving();
            FinishResize(cancel: true);
            FinishLabel(commit: false);
        };
        SizeChanged += (_, _) => _portLayoutChanged = true;
        LayoutUpdated += (_, _) => UpdateUnconnectedPortAnchors();
    }

    public ShapeViewModel? Shape
    {
        get => (ShapeViewModel?)GetValue(ShapeProperty);
        set => SetValue(ShapeProperty, value);
    }

    private void ObserveShape()
    {
        StopObserving();
        _observedShape = Shape;
        _portLayoutChanged = true;
        if (_observedShape != null)
            _observedShape.PropertyChanged += ShapeChanged;
        UpdateEditState();
    }

    private void StopObserving()
    {
        if (_observedShape != null)
            _observedShape.PropertyChanged -= ShapeChanged;
        _observedShape = null;
    }

    private void ShapeChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName is nameof(ShapeViewModel.IsSelected) or nameof(ShapeViewModel.CanEdit))
            UpdateEditState();
        if (args.PropertyName == nameof(ShapeViewModel.Location))
            _portLayoutChanged = true;
    }

    private void UpdateEditState()
    {
        bool canEdit = Shape?.CanEdit == true;
        bool selected = Shape?.IsSelected == true;
        bool showPorts = _container?.IsPreviewingSelection ?? selected;
        ResizeHandles.Visibility = canEdit && selected ? Visibility.Visible : Visibility.Collapsed;
        SetPortState(LeftPort, showPorts, canEdit);
        SetPortState(RightPort, showPorts, canEdit);
        SetPortState(TopPort, showPorts, canEdit);
        SetPortState(BottomPort, showPorts, canEdit);
        if (_container != null)
            Microsoft.UI.Xaml.Controls.Canvas.SetZIndex(_container, selected ? 1 : 0);

        if (!canEdit)
        {
            FinishResize(cancel: true);
            FinishLabel(commit: false);
        }
    }

    private static void SetPortState(Connector connector, bool visible, bool canEdit)
    {
        // Keep hidden ports arranged so existing connections still follow their anchors.
        connector.Opacity = visible ? 1 : 0;
        connector.IsHitTestVisible = visible && canEdit;
    }

    private void AddHandle(string name, HorizontalAlignment horizontal, VerticalAlignment vertical)
    {
        var thumb = new Thumb { Width = 8, Height = 8, HorizontalAlignment = horizontal, VerticalAlignment = vertical };
        thumb.Template = (ControlTemplate)Resources["ShapeResizeThumb"];
        thumb.SetBinding(Control.BackgroundProperty, new Binding
        {
            Source = LeftPort,
            Path = new PropertyPath(nameof(Connector.BorderBrush))
        });
        AutomationProperties.SetName(thumb, name);
        thumb.DragStarted += (_, _) =>
        {
            if (Shape is { CanEdit: true, IsSelected: true } shape)
                _resize = (shape, shape.Bounds, 0, 0);
        };
        thumb.DragDelta += (_, args) =>
        {
            if (_resize is not { } resize)
                return;

            resize.X += args.HorizontalChange;
            resize.Y += args.VerticalChange;
            _resize = resize;
            uint cell = FindEditor()?.GridCellSize ?? 5;
            double dx = Math.Truncate(resize.X / cell) * cell;
            double dy = Math.Truncate(resize.Y / cell) * cell;
            var bounds = resize.Before;
            bool left = horizontal == HorizontalAlignment.Left;
            bool top = vertical == VerticalAlignment.Top;
            dx = left ? Math.Min(dx, bounds.Width) : Math.Max(dx, -bounds.Width);
            dy = top ? Math.Min(dy, bounds.Height) : Math.Max(dy, -bounds.Height);
            resize.Shape.SetBounds(new Rect(bounds.X + (left ? dx : 0), bounds.Y + (top ? dy : 0),
                bounds.Width + (left ? -dx : dx), bounds.Height + (top ? -dy : dy)));
        };
        thumb.DragCompleted += (_, args) => FinishResize(args.Canceled);
        ResizeHandles.Children.Add(thumb);
    }

    private void FinishResize(bool cancel)
    {
        if (_resize is not { } resize)
            return;

        _resize = null;
        if (cancel)
            resize.Shape.SetBounds(resize.Before);
        else
            FindEditor()?.Model?.RecordResize(resize.Shape, resize.Before, resize.Shape.Bounds);
    }

    private ShapesEditor? FindEditor()
    {
        for (DependencyObject? parent = this; parent != null; parent = VisualTreeHelper.GetParent(parent))
        {
            if (parent is ShapesEditor editor)
                return editor;
        }
        return null;
    }

    private void UpdateUnconnectedPortAnchors()
    {
        if (!_portLayoutChanged || LeftPort.Editor == null)
            return;

        _portLayoutChanged = false;
        Refresh(LeftPort);
        Refresh(RightPort);
        Refresh(TopPort);
        Refresh(BottomPort);

        // Connected anchors use the editor's preview position during drag.
        static void Refresh(Connector port)
        {
            if (!port.IsConnected)
                port.UpdateAnchor();
        }
    }

    private void EditLabel(object sender, DoubleTappedRoutedEventArgs args)
    {
        if (Shape is not { CanEdit: true } shape)
            return;
        TextEditor.Text = shape.Text ?? string.Empty;
        TextEditor.Visibility = Visibility.Visible;
        Label.Visibility = Visibility.Collapsed;
        TextEditor.Focus(FocusState.Programmatic);
        TextEditor.SelectAll();
        args.Handled = true;
    }

    private void OnLabelKeyDown(object sender, KeyRoutedEventArgs args)
    {
        if (args.Key is VirtualKey.Enter or VirtualKey.Escape)
        {
            FinishLabel(args.Key == VirtualKey.Enter);
            args.Handled = true;
        }
    }

    private void OnLabelLostFocus(object sender, RoutedEventArgs args) => FinishLabel(commit: true);

    private void FinishLabel(bool commit)
    {
        if (TextEditor.Visibility != Visibility.Visible)
            return;

        TextEditor.Visibility = Visibility.Collapsed;
        Label.Visibility = Visibility.Visible;
        if (commit && Shape is { CanEdit: true } shape)
            shape.Text = TextEditor.Text;
    }
}

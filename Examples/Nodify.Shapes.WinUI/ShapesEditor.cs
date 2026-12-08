using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Nodify.Interactivity;
using Nodify.Shapes.Canvas;
using Windows.Foundation;
using Windows.System;

namespace Nodify.Shapes.WinUI;

public sealed partial class ShapesEditor : NodifyEditor
{
    private (Pointer Pointer, ShapeViewModel Shape, Point Start)? _drawing;
    private InputSystemCursor? _drawingCursor;

    public ShapesEditor()
    {
        GridCellSize = 5;
        AddHandler(PointerPressedEvent, new PointerEventHandler(BeginDrawing), true);
        AddHandler(PointerMovedEvent, new PointerEventHandler(UpdateDrawing), true);
        AddHandler(PointerReleasedEvent, new PointerEventHandler(EndDrawing), true);
        AddHandler(PointerCaptureLostEvent, new PointerEventHandler(CancelDrawing), true);
        AddHandler(PointerCanceledEvent, new PointerEventHandler(CancelDrawing), true);
        AddHandler(KeyDownEvent, new KeyEventHandler(OnEscape), true);
        Unloaded += (_, _) => EndDrawing(commit: false);
    }

    public CanvasViewModel? Model { get; set; }
    public bool IsDrawingShape => _drawing.HasValue;

    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        if (element is ItemContainer container && item is ShapeViewModel shape)
        {
            container.SetBinding(ItemContainer.LocationProperty, new Binding
            {
                Source = shape,
                Path = new PropertyPath(nameof(ShapeViewModel.Location)),
                Mode = BindingMode.TwoWay
            });
            container.SetBinding(ItemContainer.SelectedBrushProperty, new Binding
            {
                Source = shape,
                Path = new PropertyPath(nameof(ShapeViewModel.BorderColor)),
                Converter = new ColorBrushConverter()
            });
            container.SelectedBorderThickness = new Thickness(1);
        }
    }

    protected override void ClearContainerForItemOverride(DependencyObject element, object item)
    {
        if (element is ItemContainer container && item is ShapeViewModel)
        {
            container.ClearValue(ItemContainer.LocationProperty);
            container.ClearValue(ItemContainer.SelectedBrushProperty);
            container.ClearValue(ItemContainer.SelectedBorderThicknessProperty);
        }
        base.ClearContainerForItemOverride(element, item);
    }

    internal void UpdateDrawingTool(CanvasTool tool)
    {
        EndDrawing(commit: false);
        ProtectedCursor = tool == CanvasTool.None ? null
            : _drawingCursor ??= InputSystemCursor.Create(InputSystemCursorShape.Cross);
    }

    private void BeginDrawing(object sender, PointerRoutedEventArgs args)
    {
        if (_drawing != null || Model is not { CanvasToolbar.SelectedTool: not CanvasTool.None } canvas ||
            !DrawingGesturesMappings.Instance.Draw.Matches(this, new InputEventArgs(InputEventKind.PointerPressed, args)) ||
            !CapturePointer(args.Pointer))
            return;

        Focus(FocusState.Pointer);
        var point = GetLocationInsideEditor(args);
        var shape = canvas.CanvasToolbar.NewShape(point);
        _drawing = (args.Pointer, shape, point);
        canvas.BeginDrawing(shape);
        args.Handled = true;
    }

    private void UpdateDrawing(object sender, PointerRoutedEventArgs args)
    {
        if (_drawing is not { } drawing || drawing.Pointer.PointerId != args.Pointer.PointerId)
            return;

        var point = GetLocationInsideEditor(args);
        drawing.Shape.SetBounds(new Rect(Math.Min(point.X, drawing.Start.X), Math.Min(point.Y, drawing.Start.Y),
            Math.Abs(point.X - drawing.Start.X), Math.Abs(point.Y - drawing.Start.Y)));
        args.Handled = true;
    }

    private void EndDrawing(object sender, PointerRoutedEventArgs args)
    {
        if (_drawing is { } drawing && drawing.Pointer.PointerId == args.Pointer.PointerId &&
            args.GetCurrentPoint(this).Properties.PointerUpdateKind == PointerUpdateKind.LeftButtonReleased)
        {
            UpdateDrawing(sender, args);
            EndDrawing(commit: true);
        }
    }

    private void CancelDrawing(object sender, PointerRoutedEventArgs args)
    {
        if (_drawing?.Pointer.PointerId == args.Pointer.PointerId)
            EndDrawing(commit: false);
    }

    private void OnEscape(object sender, KeyRoutedEventArgs args)
    {
        if (args.Key == VirtualKey.Escape && _drawing != null)
        {
            EndDrawing(commit: false);
            args.Handled = true;
        }
    }

    internal void EndDrawing(bool commit)
    {
        if (_drawing is not { } drawing)
            return;

        _drawing = null;
        ReleasePointerCapture(drawing.Pointer);
        Model?.FinishDrawing(drawing.Shape, commit);
    }
}

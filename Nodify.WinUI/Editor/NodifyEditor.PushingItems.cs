using System;
using System.Linq;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;

namespace Nodify;

[TemplatePart(Name = PushedAreaPart, Type = typeof(Rectangle))]
[StyleTypedProperty(Property = nameof(PushedAreaStyle), StyleTargetType = typeof(Rectangle))]
public partial class NodifyEditor
{
    private const string PushedAreaPart = "PART_PushedArea";
    private const double PushAreaOverhang = 100;
    private const double MinPushAreaThickness = 2;
    private Rectangle? _pushRectangle;
    private double _pushOrigin;
    private double _pushOffset;
    private bool _finishingPush;
    private InputCursor? _cursorBeforePush;
    private InputSystemCursor? _pushCursor;

    public static readonly DependencyProperty PushedAreaStyleProperty = DependencyProperty.Register(
        nameof(PushedAreaStyle), typeof(Style), typeof(NodifyEditor), new PropertyMetadata(null));
    public static readonly DependencyProperty PushedAreaProperty = DependencyProperty.Register(
        nameof(PushedArea), typeof(Rect), typeof(NodifyEditor), new PropertyMetadata(default(Rect)));
    public static readonly DependencyProperty IsPushingItemsProperty = DependencyProperty.Register(
        nameof(IsPushingItems), typeof(bool), typeof(NodifyEditor), new PropertyMetadata(false));
    public static readonly DependencyProperty PushedAreaOrientationProperty = DependencyProperty.Register(
        nameof(PushedAreaOrientation), typeof(Orientation), typeof(NodifyEditor), new PropertyMetadata(Orientation.Horizontal));

    public static bool AllowPushItemsCancellation { get; set; } = true;

    public Style? PushedAreaStyle
    {
        get => (Style?)GetValue(PushedAreaStyleProperty);
        set => SetValue(PushedAreaStyleProperty, value);
    }

    public Rect PushedArea => (Rect)GetValue(PushedAreaProperty);
    public bool IsPushingItems => (bool)GetValue(IsPushingItemsProperty);
    public Orientation PushedAreaOrientation => (Orientation)GetValue(PushedAreaOrientationProperty);

    /// <summary>Starts pushing containers at or beyond the given graph coordinate on the chosen axis.</summary>
    public void BeginPushingItems(Point location, Orientation orientation)
    {
        if (IsDragging || IsPushingItems)
            return;

        bool horizontal = orientation == Orientation.Horizontal;
        _pushOrigin = horizontal ? location.X : location.Y;
        _pushOffset = 0;
        SetValue(IsPushingItemsProperty, true);
        SetValue(PushedAreaOrientationProperty, orientation);
        BeginDragging(_realizedItems.Keys.Where(item => (horizontal ? item.Location.X : item.Location.Y) >= _pushOrigin));
        if (!IsPushingItems)
            return;
        _cursorBeforePush = ProtectedCursor;
        _pushCursor = InputSystemCursor.Create(horizontal ? InputSystemCursorShape.SizeWestEast : InputSystemCursorShape.SizeNorthSouth);
        ProtectedCursor = _pushCursor;
        SetPushedArea(_pushOrigin, 0);
    }

    /// <summary>Applies an incremental graph-space delta along the push axis.</summary>
    public void UpdatePushedArea(Point amount)
    {
        if (!IsPushingItems || _finishingPush)
            return;

        bool horizontal = PushedAreaOrientation == Orientation.Horizontal;
        double delta = horizontal ? amount.X : amount.Y;
        UpdateDragging(horizontal ? new Point(delta, 0) : new Point(0, delta));
        if (!IsPushingItems)
            return;
        _pushOffset += delta;
        double position = _pushOffset >= 0 ? _pushOrigin : SnapToGrid(_pushOrigin + _pushOffset);
        SetPushedArea(position, Math.Max(MinPushAreaThickness, SnapToGrid(_pushOffset)));
    }

    public void EndPushingItems() => FinishPushingItems(cancel: false);
    public void CancelPushingItems() => FinishPushingItems(cancel: AllowPushItemsCancellation);

    private void FinishPushingItems(bool cancel)
    {
        if (!IsPushingItems || _finishingPush)
            return;

        _finishingPush = true;
        try
        {
            if (cancel)
                CancelDragging();
            else
                EndDragging();
        }
        finally
        {
            StopAutoPan();
            SetValue(PushedAreaProperty, default(Rect));
            SetValue(IsPushingItemsProperty, false);
            RefreshPushedAreaVisual();
            if (_pushCursor != null)
            {
                if (ProtectedCursor == _pushCursor)
                    ProtectedCursor = _cursorBeforePush;
                _pushCursor.Dispose();
                _pushCursor = null;
                _cursorBeforePush = null;
            }
            _finishingPush = false;
        }
    }

    private void RefreshPushedArea()
    {
        if (!IsPushingItems || _finishingPush)
            return;

        var area = PushedArea;
        if (PushedAreaOrientation == Orientation.Horizontal)
            SetPushedArea(area.X, area.Width);
        else
            SetPushedArea(area.Y, area.Height);
    }

    private void SetPushedArea(double position, double thickness)
    {
        var area = PushedAreaOrientation == Orientation.Horizontal
            ? new Rect(position, ViewportLocation.Y - PushAreaOverhang, thickness, ViewportSize.Height + 2 * PushAreaOverhang)
            : new Rect(ViewportLocation.X - PushAreaOverhang, position, ViewportSize.Width + 2 * PushAreaOverhang, thickness);
        SetValue(PushedAreaProperty, area);
        RefreshPushedAreaVisual();
    }

    private void AttachPushedArea()
    {
        _pushRectangle = GetTemplateChild(PushedAreaPart) as Rectangle;
        RefreshPushedAreaVisual();
    }

    private void RefreshPushedAreaVisual()
    {
        if (_pushRectangle is not { } rectangle)
            return;
        var area = PushedArea;
        // The overlay is in viewport DIPs so its styled stroke does not scale with the graph.
        var position = ViewportTransform.TransformPoint(new Point(area.X, area.Y));
        Canvas.SetLeft(rectangle, position.X);
        Canvas.SetTop(rectangle, position.Y);
        rectangle.Width = area.Width * ViewportZoom;
        rectangle.Height = area.Height * ViewportZoom;
        rectangle.Visibility = IsPushingItems ? Visibility.Visible : Visibility.Collapsed;
    }
}

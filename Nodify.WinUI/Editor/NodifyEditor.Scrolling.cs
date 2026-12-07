using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls.Primitives;
using Windows.Foundation;

namespace Nodify;

[TemplatePart(Name = HorizontalBarPart, Type = typeof(ScrollBar))]
[TemplatePart(Name = VerticalBarPart, Type = typeof(ScrollBar))]
public partial class NodifyEditor
{
    private const string HorizontalBarPart = "PART_HorizontalScrollBar";
    private const string VerticalBarPart = "PART_VerticalScrollBar";

    public static readonly DependencyProperty HorizontalScrollBarVisibilityProperty = DependencyProperty.Register(
        nameof(HorizontalScrollBarVisibility), typeof(Visibility), typeof(NodifyEditor), new PropertyMetadata(Visibility.Collapsed));

    public static readonly DependencyProperty VerticalScrollBarVisibilityProperty = DependencyProperty.Register(
        nameof(VerticalScrollBarVisibility), typeof(Visibility), typeof(NodifyEditor), new PropertyMetadata(Visibility.Collapsed));

    public Visibility HorizontalScrollBarVisibility
    {
        get => (Visibility)GetValue(HorizontalScrollBarVisibilityProperty);
        set => SetValue(HorizontalScrollBarVisibilityProperty, value);
    }

    public Visibility VerticalScrollBarVisibility
    {
        get => (Visibility)GetValue(VerticalScrollBarVisibilityProperty);
        set => SetValue(VerticalScrollBarVisibilityProperty, value);
    }

    public static double ScrollIncrement { get; set; } = 60;
    public double ExtentWidth { get; private set; }
    public double ExtentHeight { get; private set; }
    public double HorizontalOffset { get; private set; }
    public double VerticalOffset { get; private set; }
    public double ViewportWidth => ViewportSize.Width;
    public double ViewportHeight => ViewportSize.Height;

    private ScrollBar? _horizontalBar;
    private ScrollBar? _verticalBar;
    private Point? _scrollOrigin;
    private bool _settingViewportOffset;
    private bool _updatingBars;

    public void LineLeft() => ScrollBy(-ScrollIncrement / ViewportZoom, 0);
    public void LineRight() => ScrollBy(ScrollIncrement / ViewportZoom, 0);
    public void LineUp() => ScrollBy(0, -ScrollIncrement / ViewportZoom);
    public void LineDown() => ScrollBy(0, ScrollIncrement / ViewportZoom);
    public void MouseWheelLeft() => LineLeft();
    public void MouseWheelRight() => LineRight();
    public void MouseWheelUp() => LineUp();
    public void MouseWheelDown() => LineDown();
    public void PageLeft() => ScrollBy(-ViewportSize.Width, 0);
    public void PageRight() => ScrollBy(ViewportSize.Width, 0);
    public void PageUp() => ScrollBy(0, -ViewportSize.Height);
    public void PageDown() => ScrollBy(0, ViewportSize.Height);

    private void ScrollBy(double dx, double dy) =>
        ViewportLocation = new Point(ViewportLocation.X + dx, ViewportLocation.Y + dy);

    public void SetHorizontalOffset(double offset) => SetScrollOffsets(NormalizeOffset(offset), VerticalOffset);
    public void SetVerticalOffset(double offset) => SetScrollOffsets(HorizontalOffset, NormalizeOffset(offset));

    private static double NormalizeOffset(double offset) => double.IsInfinity(offset) ? 0 : offset;

    private void SetScrollOffsets(double horizontal, double vertical)
    {
        // Keep the reference point stable across successive thumb updates, including when
        // the viewport starts to the left of, or above, every node.
        Point origin = _scrollOrigin ??= new Point(
            Math.Min(ItemsExtent.X, ViewportLocation.X), Math.Min(ItemsExtent.Y, ViewportLocation.Y));
        HorizontalOffset = horizontal;
        VerticalOffset = vertical;
        _settingViewportOffset = true;
        try
        {
            ViewportLocation = new Point(origin.X + horizontal, origin.Y + vertical);
        }
        finally
        {
            _settingViewportOffset = false;
        }
        SyncScrollBars();
    }

    private void AttachScrollBars()
    {
        if (_horizontalBar != null)
        {
            _horizontalBar.Scroll -= OnBarScroll;
            _horizontalBar.ValueChanged -= OnBarValueChanged;
        }
        if (_verticalBar != null)
        {
            _verticalBar.Scroll -= OnBarScroll;
            _verticalBar.ValueChanged -= OnBarValueChanged;
        }
        _horizontalBar = GetTemplateChild(HorizontalBarPart) as ScrollBar;
        _verticalBar = GetTemplateChild(VerticalBarPart) as ScrollBar;
        if (_horizontalBar != null)
        {
            _horizontalBar.Scroll += OnBarScroll;
            _horizontalBar.ValueChanged += OnBarValueChanged;
        }
        if (_verticalBar != null)
        {
            _verticalBar.Scroll += OnBarScroll;
            _verticalBar.ValueChanged += OnBarValueChanged;
        }
        UpdateScrollBars();
    }

    private void OnBarValueChanged(object sender, RangeBaseValueChangedEventArgs args) =>
        ApplyBarOffset(sender, args.NewValue);

    private void OnBarScroll(object sender, ScrollEventArgs args)
    {
        if (args.ScrollEventType != ScrollEventType.EndScroll)
            ApplyBarOffset(sender, args.NewValue);
    }

    private void ApplyBarOffset(object sender, double value)
    {
        if (_updatingBars)
            return;
        if (ReferenceEquals(sender, _horizontalBar))
        {
            if (HorizontalOffset != value)
                SetHorizontalOffset(value);
        }
        else if (VerticalOffset != value)
            SetVerticalOffset(value);
    }

    private void UpdateScrollBars()
    {
        if (_settingViewportOffset)
            return;

        _scrollOrigin = null;
        var viewport = ViewportLocation;
        var size = ViewportSize;
        var items = ItemsExtent;
        ExtentWidth = Math.Max(items.Right, viewport.X + size.Width) - Math.Min(items.X, viewport.X);
        ExtentHeight = Math.Max(items.Bottom, viewport.Y + size.Height) - Math.Min(items.Y, viewport.Y);
        HorizontalOffset = Math.Max(0, viewport.X - items.X);
        VerticalOffset = Math.Max(0, viewport.Y - items.Y);
        SyncScrollBars();
    }

    private void SyncScrollBars()
    {
        _updatingBars = true;
        try
        {
            ConfigureBar(_horizontalBar, ViewportSize.Width, ExtentWidth, HorizontalOffset);
            ConfigureBar(_verticalBar, ViewportSize.Height, ExtentHeight, VerticalOffset);
        }
        finally
        {
            _updatingBars = false;
        }
    }

    private void ConfigureBar(ScrollBar? bar, double viewport, double extent, double offset)
    {
        if (bar == null)
            return;
        // WPF exposes a NaN offset to callers until the next finite offset. The native
        // RangeBase still needs a finite range and value during that interval.
        if (!double.IsFinite(extent) || !double.IsFinite(viewport))
            return;
        bar.Maximum = Math.Max(0, extent - viewport);
        bar.ViewportSize = viewport;
        bar.LargeChange = viewport;
        bar.SmallChange = ScrollIncrement / ViewportZoom;
        if (double.IsFinite(offset))
            bar.Value = Math.Clamp(offset, 0, bar.Maximum);
    }
}

using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;

namespace Nodify;

/// <summary>Arranges graph items at their graph coordinates and reports their combined bounds.</summary>
public partial class NodifyCanvas : Panel
{
    public static readonly DependencyProperty ExtentProperty = DependencyProperty.Register(
        nameof(Extent), typeof(Rect), typeof(NodifyCanvas), new PropertyMetadata(default(Rect)));

    public Rect Extent
    {
        get => (Rect)GetValue(ExtentProperty);
        set => SetValue(ExtentProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var unlimited = new Size(double.PositiveInfinity, double.PositiveInfinity);
        foreach (var child in Children)
            child.Measure(unlimited);
        return default;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        double left = double.PositiveInfinity, top = double.PositiveInfinity;
        double right = double.NegativeInfinity, bottom = double.NegativeInfinity;
        foreach (var child in Children)
        {
            if (child is not INodifyCanvasItem item)
            {
                // Connections share the presenter and express their path in graph coordinates.
                child.Arrange(new Rect(default, child.DesiredSize));
                continue;
            }

            var location = item.Location;
            item.Arrange(new Rect(location, item.DesiredSize));
            left = Math.Min(left, location.X);
            top = Math.Min(top, location.Y);
            right = Math.Max(right, location.X + child.RenderSize.Width);
            bottom = Math.Max(bottom, location.Y + child.RenderSize.Height);
        }
        var bounds = double.IsPositiveInfinity(left) ? default : new Rect(left, top, right - left, bottom - top);
        if (Extent != bounds)
            Extent = bounds;
        for (DependencyObject? parent = VisualTreeHelper.GetParent(this); parent != null; parent = VisualTreeHelper.GetParent(parent))
        {
            if (parent is DecoratorsControl decorators)
            {
                if (ReferenceEquals(decorators.ItemsPanelRoot, this))
                    decorators.UpdateExtent(bounds);
                break;
            }
            if (parent is NodifyEditor editor)
            {
                if (editor.ItemsPanelRoot == this && editor.ItemsExtent != bounds)
                    editor.ItemsExtent = bounds;
                break;
            }
        }
        return finalSize;
    }
}

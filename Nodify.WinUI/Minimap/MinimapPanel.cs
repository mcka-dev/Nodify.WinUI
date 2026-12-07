using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;

namespace Nodify;

/// <summary>Positions minimap items relative to their shared graph extent.</summary>
public sealed partial class MinimapPanel : Panel
{
    private Rect _extent;

    protected override Size MeasureOverride(Size availableSize)
    {
        double left = double.PositiveInfinity;
        double top = double.PositiveInfinity;
        double right = double.NegativeInfinity;
        double bottom = double.NegativeInfinity;
        foreach (var child in Children)
        {
            child.Measure(availableSize);
            var location = GetLocation(child);
            left = Math.Min(left, location.X);
            top = Math.Min(top, location.Y);
            right = Math.Max(right, location.X + child.DesiredSize.Width);
            bottom = Math.Max(bottom, location.Y + child.DesiredSize.Height);
        }

        var itemsExtent = double.IsPositiveInfinity(left) ? default : new Rect(left, top, right - left, bottom - top);
        var owner = FindOwner();
        Size viewportSize = owner?.ViewportSize ?? default;
        _extent = itemsExtent;
        if (owner?.ResizeToViewport == true)
        {
            var viewport = new Rect(owner.ViewportLocation, viewportSize);
            _extent = new Rect(
                new Point(Math.Min(itemsExtent.Left, viewport.Left), Math.Min(itemsExtent.Top, viewport.Top)),
                new Point(Math.Max(itemsExtent.Right, viewport.Right), Math.Max(itemsExtent.Bottom, viewport.Bottom)));
        }
        owner?.ApplyMeasuredExtents(this, _extent, itemsExtent);
        return new Size(Math.Max(_extent.Width, viewportSize.Width), Math.Max(_extent.Height, viewportSize.Height));
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        foreach (var child in Children)
        {
            var location = GetLocation(child);
            child.Arrange(new Rect(new Point(location.X - _extent.X, location.Y - _extent.Y), child.DesiredSize));
        }

        return finalSize;
    }

    private static Point GetLocation(UIElement child) => child is MinimapItem item ? item.Location : default;

    private Minimap? FindOwner()
    {
        for (var element = VisualTreeHelper.GetParent(this); element != null; element = VisualTreeHelper.GetParent(element))
            if (element is Minimap owner)
                return owner;
        return null;
    }
}

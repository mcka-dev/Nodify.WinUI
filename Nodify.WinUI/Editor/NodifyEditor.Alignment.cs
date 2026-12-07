using System;
using System.Collections.Generic;
using System.Linq;
using Windows.Foundation;

namespace Nodify;

public partial class NodifyEditor
{
    /// <summary>Aligns the selected containers in graph coordinates.</summary>
    /// <param name="alignment">The edge or center to align.</param>
    /// <param name="relativeTo">An optional container that determines the target coordinate.</param>
    public void AlignSelection(Alignment alignment, ItemContainer? relativeTo = null) =>
        AlignContainers(SelectedContainers, alignment, relativeTo);

    /// <summary>Aligns the given containers in graph coordinates.</summary>
    /// <remarks>An active drag takes precedence over alignment.</remarks>
    public void AlignContainers(IEnumerable<ItemContainer> containers, Alignment alignment, ItemContainer? relativeTo = null)
    {
        if (IsDragging)
            return;

        try
        {
            IsDragging = true;
            IsBulkUpdatingItems = true;
            var targets = containers.ToArray();
            bool horizontal = alignment is Alignment.Left or Alignment.Right or Alignment.Center;
            Func<ItemContainer, double> offset = alignment switch
            {
                Alignment.Top or Alignment.Left => static _ => 0,
                Alignment.Bottom => static container => container.ActualHeight,
                Alignment.Right => static container => container.ActualWidth,
                Alignment.Middle => static container => container.ActualHeight / 2,
                Alignment.Center => static container => container.ActualWidth / 2,
                _ => throw new ArgumentOutOfRangeException(nameof(alignment), alignment, null)
            };

            double coordinate = relativeTo != null ? Anchor(relativeTo) : alignment switch
            {
                Alignment.Top or Alignment.Left => targets.Min(Anchor),
                Alignment.Bottom or Alignment.Right => targets.Max(Anchor),
                _ => targets.Average(Anchor)
            };

            foreach (var target in targets)
            {
                var location = target.Location;
                double aligned = coordinate - offset(target);
                target.Location = horizontal ? new Point(aligned, location.Y) : new Point(location.X, aligned);
            }

            double Anchor(ItemContainer container) =>
                (horizontal ? container.Location.X : container.Location.Y) + offset(container);
        }
        finally
        {
            EndBulkMove();
            IsDragging = false;
        }
    }
}

using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.Foundation;

namespace Nodify.Interactivity;

internal static class GraphFocusNavigation
{
    internal static bool CanFocus(Control element) =>
        element.IsLoaded && element.IsEnabled && element.IsTabStop && element.Visibility == Visibility.Visible;

    internal static T? FindNext<T>(IReadOnlyList<T> targets, T? current, Rect viewport, FocusNavigationDirection direction)
        where T : Control, IKeyboardFocusTarget<T>
    {
        if (targets.Count == 0)
            return null;

        if (current == null)
        {
            foreach (var target in targets)
                if (Intersects(target.Bounds, viewport))
                    return target;
            return targets[0];
        }

        if (direction is FocusNavigationDirection.Next or FocusNavigationDirection.Previous)
        {
            int step = direction == FocusNavigationDirection.Next ? 1 : -1;
            for (int i = 0; i < targets.Count; i++)
                if (ReferenceEquals(current, targets[i]))
                    return targets[(i + step + targets.Count) % targets.Count];
            return targets[step > 0 ? 0 : targets.Count - 1];
        }

        if (direction == FocusNavigationDirection.None)
            return null;

        Rect bounds = current.Bounds;
        double origin = Axis(bounds, direction);
        double closestDistance = double.PositiveInfinity;
        double wrapAxis = double.PositiveInfinity;
        T? closest = null, wrap = null;
        foreach (var candidate in targets)
        {
            Rect candidateBounds = candidate.Bounds;
            double coordinate = Axis(candidateBounds, direction);
            if (coordinate < wrapAxis)
            {
                wrap = candidate;
                wrapAxis = coordinate;
            }
            if (coordinate <= origin)
                continue;
            double dx = candidateBounds.Left - bounds.Left;
            double dy = candidateBounds.Top - bounds.Top;
            double distance = dx * dx + dy * dy;
            if (distance < closestDistance)
            {
                closest = candidate;
                closestDistance = distance;
            }
        }
        return closest ?? wrap;
    }

    private static double Axis(Rect bounds, FocusNavigationDirection direction) => direction switch
    {
        FocusNavigationDirection.Left => -bounds.Left,
        FocusNavigationDirection.Right => bounds.Left,
        FocusNavigationDirection.Up => -bounds.Top,
        FocusNavigationDirection.Down => bounds.Top,
        _ => double.NaN
    };

    private static bool Intersects(Rect first, Rect second) =>
        first.Left <= second.Right && first.Right >= second.Left && first.Top <= second.Bottom && first.Bottom >= second.Top;
}

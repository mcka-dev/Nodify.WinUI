using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;

namespace Nodify.Interactivity;

internal sealed class GraphFocusHistory<T> where T : Control
{
    private WeakReference<T>? _last;
    private WeakReference<T>? _previous;
    private FocusNavigationDirection _direction;

    internal T? Last => Read(_last);

    internal void Remember(T element) => _last = new(element);

    internal bool TryMove(T? current, FocusNavigationDirection direction, Func<T?> next, Func<T, bool> owns, Action<T> focused)
    {
        T? target = AreOpposite(_direction, direction) && ReferenceEquals(current, Last) ? Read(_previous) : null;
        if (target == null || !TryFocus(target, owns, focused))
        {
            target = next();
            if (target == null || !TryFocus(target, owns, focused))
                return false;
        }

        _previous = current == null ? null : new(current);
        _direction = direction;
        return true;
    }

    internal bool TryRestore(Func<T, bool> owns, Action<T> focused) => Last is { } target && TryFocus(target, owns, focused);

    private bool TryFocus(T target, Func<T, bool> owns, Action<T> focused)
    {
        if (!owns(target) || !GraphFocusNavigation.CanFocus(target))
            return false;
        bool alreadyFocused = target.XamlRoot is { } root && ReferenceEquals(FocusManager.GetFocusedElement(root), target);
        if (!alreadyFocused)
        {
            if (!target.Focus(FocusState.Keyboard))
                return false;
            focused(target);
        }
        Remember(target);
        return true;
    }

    private static T? Read(WeakReference<T>? reference) => reference?.TryGetTarget(out var element) == true ? element : null;

    private static bool AreOpposite(FocusNavigationDirection first, FocusNavigationDirection second) => (first, second) switch
    {
        (FocusNavigationDirection.Left, FocusNavigationDirection.Right) or
        (FocusNavigationDirection.Right, FocusNavigationDirection.Left) or
        (FocusNavigationDirection.Up, FocusNavigationDirection.Down) or
        (FocusNavigationDirection.Down, FocusNavigationDirection.Up) or
        (FocusNavigationDirection.Next, FocusNavigationDirection.Previous) or
        (FocusNavigationDirection.Previous, FocusNavigationDirection.Next) => true,
        _ => false
    };
}

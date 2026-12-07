using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;

namespace Nodify.Events;

internal static class EditorEventRoute<T> where T : EditorRoutedEventArgs
{
    // Match subscriptions to their visual's lifetime, including handlers that reference the visual.
    private static readonly ConditionalWeakTable<UIElement, List<Subscription>> Handlers = new();

    internal static void Add(UIElement target, EventHandler<T> handler, bool handledEventsToo, object? key = null)
    {
        ArgumentNullException.ThrowIfNull(handler);
        Handlers.GetOrCreateValue(target).Add(new Subscription(handler, handledEventsToo, key));
    }

    internal static void Remove(UIElement target, EventHandler<T> handler, object? key = null)
    {
        if (Handlers.TryGetValue(target, out var handlers))
        {
            int index = handlers.FindLastIndex(subscription => ReferenceEquals(subscription.Key, key) && subscription.Handler == handler);
            if (index >= 0)
                handlers.RemoveAt(index);
        }
    }

    internal static void Raise(UIElement source, T args, object? key = null)
    {
        // Snapshot the complete route before callbacks can remove or reparent the source.
        List<(UIElement Sender, Subscription Listener)>? route = null;
        for (DependencyObject? current = source; current != null; current = VisualTreeHelper.GetParent(current))
        {
            if (current is UIElement element && Handlers.TryGetValue(element, out var listeners))
            {
                foreach (var listener in listeners)
                {
                    if (ReferenceEquals(listener.Key, key))
                        (route ??= new()).Add((element, listener));
                }
            }
        }

        if (route == null)
            return;

        foreach (var (sender, listener) in route)
        {
            if (!args.Handled || listener.HandledEventsToo)
                listener.Handler(sender, args);
        }
    }

    private readonly record struct Subscription(EventHandler<T> Handler, bool HandledEventsToo, object? Key);
}

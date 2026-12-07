using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;

namespace Nodify.Interactivity;

public partial class InputProcessor
{
    private WeakReference<FrameworkElement>? _owner;

    internal void Attach(FrameworkElement element)
    {
        _owner = new WeakReference<FrameworkElement>(element);
        // Register with handledEventsToo so each individual input handler can decide
        // whether it needs handled events, including input consumed by a child control.
        element.AddHandler(UIElement.PointerPressedEvent, new PointerEventHandler(static (s, e) => Dispatch(s, new InputEventArgs(InputEventKind.PointerPressed, e))), true);
        element.AddHandler(UIElement.PointerReleasedEvent, new PointerEventHandler(static (s, e) => Dispatch(s, new InputEventArgs(InputEventKind.PointerReleased, e))), true);
        element.AddHandler(UIElement.PointerMovedEvent, new PointerEventHandler(static (s, e) => Dispatch(s, new InputEventArgs(InputEventKind.PointerMoved, e))), true);
        element.AddHandler(UIElement.PointerWheelChangedEvent, new PointerEventHandler(static (s, e) => Dispatch(s, new InputEventArgs(InputEventKind.PointerWheelChanged, e))), true);
        element.AddHandler(UIElement.PointerCanceledEvent, new PointerEventHandler(static (s, e) => Dispatch(s, new InputEventArgs(InputEventKind.PointerCanceled, e))), true);
        element.AddHandler(UIElement.PointerCaptureLostEvent, new PointerEventHandler(static (s, e) => Dispatch(s, new InputEventArgs(InputEventKind.PointerCaptureLost, e))), true);
        element.AddHandler(UIElement.KeyDownEvent, new KeyEventHandler(static (s, e) => Dispatch(s, new InputEventArgs(InputEventKind.KeyDown, e))), true);
        element.AddHandler(UIElement.KeyUpEvent, new KeyEventHandler(static (s, e) => Dispatch(s, new InputEventArgs(InputEventKind.KeyUp, e))), true);
        if (element is BaseConnection)
            element.AddHandler(UIElement.DoubleTappedEvent, new DoubleTappedEventHandler(static (s, e) => Dispatch(s, new InputEventArgs(e))), true);
    }

    private static void Dispatch(object sender, InputEventArgs e)
    {
        if (IsNestedSource((UIElement)sender, e))
            return;
        if (sender is NodifyEditor editor)
            editor.ProcessInputEvent(e);
        else if (sender is ItemContainer container)
            container.ProcessInputEvent(e);
        else if (sender is Connector connector)
            connector.ProcessInputEvent(e);
        else if (sender is BaseConnection connection)
            connection.ProcessInputEvent(e);
        else if (sender is Minimap minimap)
            minimap.ProcessInputEvent(e);
    }

    private static bool IsNestedSource(UIElement owner, InputEventArgs e)
    {
        bool crossedNestedControl = false;
        for (var source = e.OriginalSource as DependencyObject; source != null; source = VisualTreeHelper.GetParent(source))
        {
            if (ReferenceEquals(source, owner))
            {
                if (!crossedNestedControl || e.PointerArgs == null)
                    return crossedNestedControl;
                var captures = owner.PointerCaptures;
                if (captures != null)
                {
                    foreach (var pointer in captures)
                        if (pointer.PointerId == e.PointerArgs.Pointer.PointerId)
                            return false;
                }
                return true;
            }
            if (source is NodifyEditor or Minimap || (owner is ItemContainer && source is ItemContainer) ||
                (owner is Connector && source is Connector) || (owner is BaseConnection && source is BaseConnection))
                crossedNestedControl = true;
        }
        // During capture WinUI routes to the owner even when OriginalSource is the
        // hit-tested element outside that owner's subtree.
        return false;
    }

    internal void ProcessRoutedEvent(FrameworkElement owner, InputEventArgs e)
    {
        ProcessEvent(e);
        if (RequiresInputCapture || e.Kind is not (InputEventKind.PointerReleased or InputEventKind.KeyUp))
            return;

        var captures = owner.PointerCaptures;
        if (captures == null)
            return;
        for (int i = captures.Count - 1; i >= 0; i--)
        {
            var pointer = captures[i];
            if (!pointer.IsInContact && (e.KeyArgs != null || e.PointerArgs?.Pointer.PointerId == pointer.PointerId))
                owner.ReleasePointerCapture(pointer);
        }
    }
}

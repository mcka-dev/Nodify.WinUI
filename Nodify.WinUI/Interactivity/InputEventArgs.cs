using System;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace Nodify.Interactivity;

/// <summary>A WinUI routed input event with access to the original native arguments.</summary>
public readonly struct InputEventArgs
{
    public InputEventArgs(InputEventKind kind, PointerRoutedEventArgs args)
    {
        if (kind is < InputEventKind.PointerPressed or > InputEventKind.PointerCaptureLost)
            throw new ArgumentOutOfRangeException(nameof(kind));
        Kind = kind;
        PointerArgs = args ?? throw new ArgumentNullException(nameof(args));
        KeyArgs = null;
        DoubleTapArgs = null;
    }

    public InputEventArgs(InputEventKind kind, KeyRoutedEventArgs args)
    {
        if (kind is not (InputEventKind.KeyDown or InputEventKind.KeyUp))
            throw new ArgumentOutOfRangeException(nameof(kind));
        Kind = kind;
        KeyArgs = args ?? throw new ArgumentNullException(nameof(args));
        PointerArgs = null;
        DoubleTapArgs = null;
    }

    public InputEventArgs(DoubleTappedRoutedEventArgs args)
    {
        Kind = InputEventKind.DoubleTapped;
        DoubleTapArgs = args ?? throw new ArgumentNullException(nameof(args));
        PointerArgs = null;
        KeyArgs = null;
    }

    public InputEventKind Kind { get; }
    public RoutedEvent RoutedEvent => Kind switch
    {
        InputEventKind.PointerPressed => UIElement.PointerPressedEvent,
        InputEventKind.PointerReleased => UIElement.PointerReleasedEvent,
        InputEventKind.PointerMoved => UIElement.PointerMovedEvent,
        InputEventKind.PointerWheelChanged => UIElement.PointerWheelChangedEvent,
        InputEventKind.PointerCanceled => UIElement.PointerCanceledEvent,
        InputEventKind.PointerCaptureLost => UIElement.PointerCaptureLostEvent,
        InputEventKind.KeyDown => UIElement.KeyDownEvent,
        InputEventKind.KeyUp => UIElement.KeyUpEvent,
        InputEventKind.DoubleTapped => UIElement.DoubleTappedEvent,
        _ => throw new InvalidOperationException()
    };
    public PointerRoutedEventArgs? PointerArgs { get; }
    public KeyRoutedEventArgs? KeyArgs { get; }
    public DoubleTappedRoutedEventArgs? DoubleTapArgs { get; }
    public object OriginalSource => ((RoutedEventArgs?)PointerArgs ?? (RoutedEventArgs?)KeyArgs ?? DoubleTapArgs!).OriginalSource;
    public VirtualKeyModifiers KeyModifiers => PointerArgs?.KeyModifiers ?? KeyboardState.Modifiers;

    public PointerPoint? GetCurrentPoint(UIElement relativeTo) => PointerArgs?.GetCurrentPoint(relativeTo);

    public bool Handled
    {
        get => PointerArgs?.Handled ?? KeyArgs?.Handled ?? DoubleTapArgs!.Handled;
        set
        {
            if (PointerArgs is { } pointer)
                pointer.Handled = value;
            else if (KeyArgs is { } key)
                key.Handled = value;
            else
                DoubleTapArgs!.Handled = value;
        }
    }
}

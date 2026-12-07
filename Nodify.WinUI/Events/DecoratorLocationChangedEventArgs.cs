using Windows.Foundation;

namespace Nodify.Events;

/// <summary>Describes a location change as it bubbles from a decorator through the visual tree.</summary>
public sealed class DecoratorLocationChangedEventArgs : EditorRoutedEventArgs
{
    internal DecoratorLocationChangedEventArgs(DecoratorContainer source, Point oldLocation, Point newLocation)
    {
        OriginalSource = source;
        OldLocation = oldLocation;
        NewLocation = newLocation;
    }

    public DecoratorContainer OriginalSource { get; }
    public DecoratorContainer Source => OriginalSource;
    public Point OldLocation { get; }
    public Point NewLocation { get; }
}

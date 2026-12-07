using System;
using Windows.Foundation;

namespace Nodify.Events;

/// <summary>Describes a location change as it bubbles from an item through the visual tree.</summary>
public sealed class LocationChangedEventArgs : EditorRoutedEventArgs
{
    internal LocationChangedEventArgs(ItemContainer source, Point oldLocation, Point newLocation)
    {
        OriginalSource = source;
        OldLocation = oldLocation;
        NewLocation = newLocation;
    }

    public ItemContainer OriginalSource { get; }
    public ItemContainer Source => OriginalSource;
    public Point OldLocation { get; }
    public Point NewLocation { get; }
}

using System;
using System.Collections.Generic;

namespace Nodify.Interactivity;

public interface IKeyboardNavigationLayerGroup : IReadOnlyCollection<IKeyboardNavigationLayer>
{
    IKeyboardNavigationLayer? ActiveNavigationLayer { get; }
    event Action<KeyboardNavigationLayerId>? ActiveNavigationLayerChanged;
    bool ActivateNextNavigationLayer();
    bool ActivatePreviousNavigationLayer();
    bool RegisterNavigationLayer(IKeyboardNavigationLayer layer);
    bool RemoveNavigationLayer(KeyboardNavigationLayerId layerId);
    bool ActivateNavigationLayer(KeyboardNavigationLayerId layerId);
}

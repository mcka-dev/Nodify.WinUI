using System.Windows;
using System.Windows.Input;
using Nodify.Interactivity;

namespace Nodify.Wpf.ContractTests;

internal sealed class NavigationLayerProbe(KeyboardNavigationLayerId id) : IKeyboardNavigationLayer
{
    public KeyboardNavigationLayerId Id => id;
    public IKeyboardFocusTarget<UIElement>? LastFocusedElement => null;
    internal List<string> Calls { get; } = new();

    public bool TryMoveFocus(TraversalRequest request)
    {
        Calls.Add(request.FocusNavigationDirection.ToString());
        return true;
    }

    public bool TryRestoreFocus()
    {
        Calls.Add("restore");
        return false;
    }

    public void OnActivated() => Calls.Add("activate");
    public void OnDeactivated() => Calls.Add("deactivate");
}

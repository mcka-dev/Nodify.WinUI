using Microsoft.UI.Input;
using Microsoft.UI.Xaml;

namespace Nodify.Interactivity;

public static partial class ConnectorState
{
    public class Default(Connector connector) : InputElementState<Connector>(connector)
    {
        protected override void OnEvent(InputEventArgs e)
        {
            if (e.Kind == InputEventKind.PointerPressed && Element.HasContextMenu &&
                e.GetCurrentPoint(Element)?.Properties.PointerUpdateKind == PointerUpdateKind.RightButtonPressed)
            {
                Element.Focus(FocusState.Pointer);
                e.Handled = true;
            }
        }
    }
}

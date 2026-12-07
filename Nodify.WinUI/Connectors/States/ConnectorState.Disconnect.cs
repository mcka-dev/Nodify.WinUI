namespace Nodify.Interactivity;

public static partial class ConnectorState
{
    public class Disconnect(Connector connector) : InputElementState<Connector>(connector)
    {
        protected override void OnEvent(InputEventArgs e)
        {
            if (!Element.ActualGestures.Connector.Disconnect.Matches(Element, e))
                return;

            switch (e.Kind)
            {
                case InputEventKind.PointerPressed:
                    Element.Focus(Microsoft.UI.Xaml.FocusState.Pointer);
                    break;
                case InputEventKind.PointerReleased:
                case InputEventKind.KeyDown:
                    Element.RemoveConnections();
                    break;
                default:
                    return;
            }

            e.Handled = true;
        }
    }
}

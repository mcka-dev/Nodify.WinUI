namespace Nodify.Interactivity;

public static partial class ConnectionState
{
    public class Disconnect(BaseConnection connection) : InputElementState<BaseConnection>(connection)
    {
        protected override void OnEvent(InputEventArgs e)
        {
            if (e.Kind is not (InputEventKind.PointerPressed or InputEventKind.PointerReleased or InputEventKind.KeyDown or InputEventKind.KeyUp) ||
                !Element.ActualGestures.Connection.Disconnect.Matches(Element, e))
                return;

            if (e.Kind is InputEventKind.PointerPressed or InputEventKind.KeyDown)
                Element.FocusConnection();
            else
                Element.Remove();
            e.Handled = true;
        }
    }
}

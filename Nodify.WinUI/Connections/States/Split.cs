using Windows.Foundation;

namespace Nodify.Interactivity;

public static partial class ConnectionState
{
    public class Split(BaseConnection connection) : InputElementState<BaseConnection>(connection)
    {
        protected override void OnEvent(InputEventArgs e)
        {
            if (e.Kind is not (InputEventKind.DoubleTapped or InputEventKind.PointerPressed or InputEventKind.KeyDown) ||
                !Element.ActualGestures.Connection.Split.Matches(Element, e))
                return;

            var coordinates = Element.Editor?.ConnectionCoordinateRoot ?? Element;
            var location = e.DoubleTapArgs?.GetPosition(coordinates) ?? e.GetCurrentPoint(coordinates)?.Position
                ?? Element.Editor?.MouseLocation ?? new Point(Element.Bounds.X, Element.Bounds.Y);
            Element.FocusConnection();
            Element.SplitAtLocation(location);
            e.Handled = true;
        }
    }
}

using System.Numerics;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml.Input;
using Windows.Foundation;

namespace Nodify.Interactivity;

public static partial class ConnectorState
{
    public class Connecting(Connector connector) : DragState<Connector>(connector)
    {
        protected override bool HasContextMenu => Element.HasContextMenu;
        protected override bool CanBegin => !Element.IsPendingConnection && Element.Editor?.PendingConnectionSource == null;
        protected override bool CanCancel => Connector.AllowPendingConnectionCancellation;
        protected override bool IsToggle => EnableToggledConnectingMode;
        protected override InputGesture DragGesture => Element.ActualGestures.Connector.Connect;
        protected override InputGesture CancelGesture => Element.ActualGestures.Connector.CancelAction;

        protected override Point GetInitialPosition(InputEventArgs e)
        {
            PositionElement = Element.Editor is { } editor ? editor : Element;
            return base.GetInitialPosition(e);
        }

        protected override void OnBegin(InputEventArgs e)
        {
            Element.ConnectingInput = this;
            Element.BeginConnectingCore(Vector2.Zero, e.KeyArgs != null);
            if (!Element.IsPendingConnection)
            {
                Element.ConnectingInput = null;
                ClearSession();
                e.Handled = true;
            }
            else if (Element.Editor is { } editor && e.GetCurrentPoint(editor) is { } point)
            {
                editor.TrackConnectionPointer(Element, point.Position);
            }
        }

        protected override void OnEnd(InputEventArgs e)
        {
            if (e.Kind == InputEventKind.PointerReleased)
                UpdateEndpoint(e.PointerArgs!);
            Element.EndConnecting();
        }

        protected override void OnCancel(InputEventArgs e) => Element.CancelConnecting();

        protected override void OnPointerPressed(PointerRoutedEventArgs e)
        {
            if (IsDragging)
                e.Handled = true;
        }

        protected override void OnPointerMoved(PointerRoutedEventArgs e)
        {
            if (!IsDragging || e.GetCurrentPoint(PositionElement).Properties.PointerUpdateKind != PointerUpdateKind.Other)
                return;

            UpdateEndpoint(e, trackForAutoPan: true);
            e.Handled = true;
        }

        private void UpdateEndpoint(PointerRoutedEventArgs e, bool trackForAutoPan = false)
        {
            if (Element.Editor is not { } editor)
                return;
            Point position = e.GetCurrentPoint(editor).Position;
            if (trackForAutoPan && Element.PointerCaptures is { Count: > 0 })
                editor.TrackConnectionPointer(Element, position);
            Element.UpdatePendingConnection(editor.GetLocationInsideEditor(position, editor));
        }
    }
}

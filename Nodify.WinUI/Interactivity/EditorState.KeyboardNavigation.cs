using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Windows.Foundation;
using Windows.System;

namespace Nodify.Interactivity;

public static partial class EditorState
{
    public class KeyboardNavigation(NodifyEditor element) : InputElementState<NodifyEditor>(element)
    {
        private VirtualKey? _panningTrigger;

        protected override void OnKeyDown(KeyRoutedEventArgs e)
        {
            if (e.OriginalSource is not DependencyObject source || Element.FindNavigationTrigger(source) is not { } container)
                return;

            if (!ReferenceEquals(container, source))
                return;

            var input = new InputEventArgs(InputEventKind.KeyDown, e);
            var gestures = Element.ActualGestures.Editor;
            if (gestures.Keyboard.Pan.TryGetFocusDirection(container, input, out var pan) && !Element.DisablePanning)
            {
                _panningTrigger = gestures.Keyboard.Pan.GetTrigger(pan);
                Element.UpdatePanning(DirectionDelta(pan, Element.NavigationStep));
                e.Handled = true;
            }
            else if (Element.ActiveNavigationLayer?.Id == KeyboardNavigationLayerId.Nodes && Element.SelectedContainersCount > 0 &&
                !Element.IsDragging && gestures.Keyboard.DragSelection.TryGetFocusDirection(container, input, out var drag))
            {
                var panning = DirectionDelta(drag, Element.NavigationStep);
                Element.BeginDragging();
                Element.UpdateDragging(new Point(-panning.X, -panning.Y));
                Element.EndDragging();
                if (NodifyEditor.PanViewportOnKeyboardDrag && !Element.DisablePanning)
                    Element.UpdatePanning(panning);
                e.Handled = true;
            }
            else if (gestures.Keyboard.NavigateSelection.TryGetFocusDirection(container, input, out var direction))
            {
                Element.MoveFocus(direction);
                e.Handled = true;
            }
            else if (gestures.SelectAll.Matches(container, input) && Element.Commands.SelectAll.CanExecute(null))
            {
                Element.Commands.SelectAll.Execute(null);
                e.Handled = true;
            }
            else
                Element.HandleKeyDown(e);
        }

        protected override void OnKeyUp(KeyRoutedEventArgs e)
        {
            if (e.OriginalKey == _panningTrigger)
            {
                _panningTrigger = null;
                e.Handled = true;
                return;
            }
            var input = new InputEventArgs(InputEventKind.KeyUp, e);
            var keyboard = Element.ActualGestures.Editor.Keyboard;
            if (keyboard.NextNavigationLayer.Matches(Element, input))
                e.Handled = Element.ActivateNextNavigationLayer();
            else if (keyboard.PrevNavigationLayer.Matches(Element, input))
                e.Handled = Element.ActivatePreviousNavigationLayer();
            else if (ReferenceEquals(Element.FindNavigationTrigger(e.OriginalSource as DependencyObject), e.OriginalSource))
            {
                if (keyboard.ToggleSelected.Matches(Element, input))
                    e.Handled = ToggleSelection(e.OriginalSource);
                else if (keyboard.DeselectAll.Matches(Element, input))
                    e.Handled = ClearActiveSelection();
            }
        }

        protected override void OnInputReset() => _panningTrigger = null;

        private static Point DirectionDelta(FocusNavigationDirection direction, double step) => direction switch
        {
            FocusNavigationDirection.Left => new Point(step, 0),
            FocusNavigationDirection.Right => new Point(-step, 0),
            FocusNavigationDirection.Up => new Point(0, step),
            _ => new Point(0, -step)
        };

        private bool ToggleSelection(object source)
        {
            switch (source)
            {
                case ItemContainer node when node.IsSelectable:
                    node.Select(SelectionType.Invert);
                    if (NodifyEditor.AutoPanOnNodeFocus)
                        Element.BringIntoView(node.Bounds, NodifyEditor.BringIntoViewEdgeOffset);
                    return true;
                case ConnectionContainer link when link.IsSelectable:
                    link.Select(SelectionType.Invert);
                    if (NodifyEditor.AutoPanOnNodeFocus)
                        Element.BringIntoView(link.Bounds, NodifyEditor.BringIntoViewEdgeOffset);
                    return true;
                default:
                    return false;
            }
        }

        private bool ClearActiveSelection()
        {
            if (Element.ActiveNavigationLayer?.Id == KeyboardNavigationLayerId.Nodes && Element.SelectedContainersCount > 0)
            {
                Element.UnselectAll();
                return true;
            }
            if (Element.ActiveNavigationLayer?.Id == KeyboardNavigationLayerId.Connections &&
                Element.ConnectionsHost?.HasSelectedNavigationTarget == true)
            {
                Element.UnselectAllConnections();
                return true;
            }
            return false;
        }
    }
}

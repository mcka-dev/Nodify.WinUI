using System;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;

namespace Nodify.Interactivity;

public static partial class EditorState
{
    public class PushingItems(NodifyEditor editor) : DragState<NodifyEditor>(editor)
    {
        private Action<Point>? _onAutoPan;
        private Point _previousPosition;
        private bool _beganPush;

        protected override InputGesture DragGesture => Element.ActualGestures.Editor.PushItems;
        protected override InputGesture CancelGesture => Element.ActualGestures.Editor.CancelAction;
        protected override bool CanBegin => !Element.IsSelecting && !Element.IsPanning && !Element.IsDragging &&
            !Element.IsCutting && !Element.IsPushingItems;
        protected override bool CanCancel => NodifyEditor.AllowPushItemsCancellation;
        protected override bool IsToggle => EnableToggledPushingItemsMode;

        protected override bool MatchesDragGesture(InputEventArgs e)
        {
            if (!IsDragging)
                for (var source = e.OriginalSource as Microsoft.UI.Xaml.DependencyObject;
                     source != null && !ReferenceEquals(source, Element); source = VisualTreeHelper.GetParent(source))
                    if (source is ScrollBar)
                        return false;
            return base.MatchesDragGesture(e);
        }

        protected override void OnBegin(InputEventArgs e)
        {
            _beganPush = false;
            _previousPosition = Element.MouseLocation;
            if (e.GetCurrentPoint(Element) is { } point)
                Element.TrackPushPointer(point.Position, _onAutoPan ??= MovePush);
        }

        protected override void OnPointerMoved(PointerRoutedEventArgs e)
        {
            if (!IsDragging)
                return;
            var point = e.GetCurrentPoint(Element);
            if (point.Properties.PointerUpdateKind != PointerUpdateKind.Other)
                return;
            Element.TrackPushPointer(point.Position, _onAutoPan ??= MovePush);
            MovePush(Element.MouseLocation);
        }

        private void MovePush(Point position)
        {
            double dx = position.X - _previousPosition.X;
            double dy = position.Y - _previousPosition.Y;
            if (Element.IsPushingItems)
            {
                Element.UpdatePushedArea(new Point(dx, dy));
                _previousPosition = position;
                return;
            }

            if (_beganPush)
                return;
            double threshold = NodifyEditor.MouseActionSuppressionThreshold;
            if (Math.Abs(dx) >= threshold)
                Element.BeginPushingItems(_previousPosition, Orientation.Horizontal);
            else if (Math.Abs(dy) >= threshold)
                Element.BeginPushingItems(_previousPosition, Orientation.Vertical);
            _beganPush = Element.IsPushingItems;
        }

        protected override void OnEnd(InputEventArgs e)
        {
            Element.StopAutoPan();
            Element.EndPushingItems();
        }

        protected override void OnCancel(InputEventArgs e)
        {
            Element.StopAutoPan();
            Element.CancelPushingItems();
        }
    }
}

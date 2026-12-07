using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;

namespace Nodify.Interactivity;

public static partial class EditorState
{
    public class Selecting(NodifyEditor editor) : DragState<NodifyEditor>(editor)
    {
        private EditorGestures.SelectionGestures Gestures => Element.ActualGestures.Editor.Selection;

        protected override InputGesture DragGesture => Gestures.Select;
        protected override InputGesture CancelGesture => Gestures.Cancel;
        protected override bool CanBegin => Element.CanSelectMultipleItems && !Element.IsSelecting && !Element.IsPanning &&
            !Element.IsCutting && !Element.IsPushingItems && !Element.IsConnectingInteractively;
        protected override bool CanCancel => NodifyEditor.AllowSelectionCancellation;
        protected override bool IsToggle => EnableToggledSelectingMode;

        protected override bool MatchesDragGesture(InputEventArgs e) =>
            (IsDragging || IsCanvasBackground(e.OriginalSource as DependencyObject)) && base.MatchesDragGesture(e);

        protected override void OnBegin(InputEventArgs e)
        {
            if (e.GetCurrentPoint(Element) is { } point)
                Element.TrackSelectionPointer(point.Position);
            Element.BeginSelecting(Element.MouseLocation, Gestures.Match(Element, e) ?? SelectionType.Replace);
            ProcessHandledEvents = true;
        }

        protected override void OnPointerMoved(PointerRoutedEventArgs e)
        {
            if (!IsDragging)
                return;
            var point = e.GetCurrentPoint(Element);
            if (point.Properties.PointerUpdateKind != PointerUpdateKind.Other)
                return;
            Element.TrackSelectionPointer(point.Position);
            Element.UpdateSelection(Element.MouseLocation);
            e.Handled = true;
        }

        protected override void OnEnd(InputEventArgs e)
        {
            ProcessHandledEvents = false;
            Element.StopAutoPan();
            Element.EndSelecting();
        }

        protected override void OnCancel(InputEventArgs e)
        {
            ProcessHandledEvents = false;
            Element.StopAutoPan();
            Element.CancelSelecting();
        }

        private bool IsCanvasBackground(DependencyObject? source)
        {
            for (; source != null; source = VisualTreeHelper.GetParent(source))
            {
                if (ReferenceEquals(source, Element))
                    return true;
                if (source is ItemContainer or DecoratorContainer or BaseConnection or ConnectionContainer or NodifyEditor or ScrollBar)
                    return false;
            }
            return false;
        }
    }
}

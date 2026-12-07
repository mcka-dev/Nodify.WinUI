using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;

namespace Nodify.Interactivity;

public static partial class EditorState
{
    /// <summary>Cuts connections under the editor's configured drag gesture.</summary>
    public class Cutting(NodifyEditor editor) : DragState<NodifyEditor>(editor)
    {
        protected override InputGesture DragGesture => Element.ActualGestures.Editor.Cutting;
        protected override InputGesture CancelGesture => Element.ActualGestures.Editor.CancelAction;
        protected override bool CanBegin => !Element.IsCutting && !Element.IsSelecting && !Element.IsPanning &&
            !Element.IsPushingItems && !Element.IsDragging;
        protected override bool CanCancel => NodifyEditor.AllowCuttingCancellation;
        protected override bool IsToggle => EnableToggledCuttingMode;

        protected override bool MatchesDragGesture(InputEventArgs e)
        {
            if (!IsDragging)
                for (var source = e.OriginalSource as DependencyObject;
                     source != null && !ReferenceEquals(source, Element); source = VisualTreeHelper.GetParent(source))
                    if (source is ScrollBar)
                        return false;
            return base.MatchesDragGesture(e);
        }

        protected override void OnBegin(InputEventArgs e) => Element.BeginCutting();

        protected override void OnPointerMoved(PointerRoutedEventArgs e)
        {
            if (!IsDragging || e.GetCurrentPoint(Element).Properties.PointerUpdateKind != PointerUpdateKind.Other)
                return;
            // Toggled drags receive pointer motion from XamlRoot even outside this editor's route.
            Element.UpdateCuttingLine(Element.GetLocationInsideEditor(e));
            e.Handled = true;
        }

        protected override void OnEnd(InputEventArgs e) => Element.EndCutting();

        protected override void OnCancel(InputEventArgs e) => Element.CancelCutting();
    }
}

using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;

namespace Nodify.Shapes.WinUI;

public sealed partial class ShapesConnection : StepConnection
{
    private InputSystemCursor? _handCursor;
    private bool _pointerOver;

    static ShapesConnection() => NodifyEditor.CuttingConnectionTypes.Add(typeof(ShapesConnection));

    public ShapesConnection()
    {
        RegisterPropertyChangedCallback(IsSelectedProperty, (_, _) => UpdateOutline());
    }

    public Brush? HoverOutline { get; set; }
    public Brush? SelectionOutline { get; set; }

    protected override void OnPointerEntered(PointerRoutedEventArgs args)
    {
        base.OnPointerEntered(args);
        _pointerOver = true;
        ProtectedCursor = _handCursor ??= InputSystemCursor.Create(InputSystemCursorShape.Hand);
        UpdateOutline();
    }

    protected override void OnPointerExited(PointerRoutedEventArgs args)
    {
        base.OnPointerExited(args);
        _pointerOver = false;
        UpdateOutline();
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        UpdateOutline();
    }

    private void UpdateOutline() =>
        OutlineBrush = GetIsSelected(this) ? SelectionOutline : _pointerOver ? HoverOutline : null;
}

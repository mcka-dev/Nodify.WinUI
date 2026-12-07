using Microsoft.UI.Input;
using Microsoft.UI.Xaml.Input;
using Nodify.Interactivity;
using Windows.System;

namespace ContractClient;

internal sealed class ProbeDragState(InputProbeEditor editor) : DragState<InputProbeEditor>(editor)
{
    private readonly InputGesture _drag = new AnyGesture(
        new AllGestures(new MouseGesture(PointerUpdateKind.LeftButtonPressed), new MouseGesture(PointerUpdateKind.LeftButtonPressed)),
        new KeyGesture(VirtualKey.F3));
    private readonly InputGesture _cancel = new KeyGesture(VirtualKey.Escape);

    protected override InputGesture DragGesture => _drag;
    protected override InputGesture CancelGesture => _cancel;
    internal List<string> Trace { get; } = new();
    protected override void OnBegin(InputEventArgs e) => Trace.Add($"begin {e.Kind}");
    protected override void OnEnd(InputEventArgs e) => Trace.Add($"end {e.Kind}");
    protected override void OnCancel(InputEventArgs e) => Trace.Add($"cancel {e.Kind}");
    protected override void OnPointerMoved(PointerRoutedEventArgs e) => Trace.Add("move");
}

using Microsoft.UI.Input;
using Microsoft.UI.Xaml.Input;
using Nodify.Interactivity;
using Windows.System;

namespace Nodify.Playground.WinUI;

internal sealed class RetargetConnections(Connector connector) : DragState<Connector>(connector)
{
    private static readonly InputGesture Reconnect = new MouseGesture(
        PointerUpdateKind.LeftButtonPressed, VirtualKeyModifiers.Control, ignoreModifierKeysOnRelease: true);

    private PlaygroundEditor? _editor;
    private ConnectorViewModel? _source;
    private Connector? _target;

    protected override InputGesture DragGesture => Reconnect;
    protected override InputGesture CancelGesture => Element.ActualGestures.Connector.CancelAction;
    protected override bool IsToggle => (_editor ?? Element.Editor as PlaygroundEditor)?.Settings.StickyConnections == true;
    protected override bool CanBegin => Element.Editor is PlaygroundEditor { IsRetargeting: false, IsMakingConnection: false } &&
        Element.DataContext is ConnectorViewModel { IsConnected: true, Flow: ConnectorFlow.Input };

    protected override void OnBegin(InputEventArgs e)
    {
        _editor = (PlaygroundEditor)Element.Editor!;
        _source = (ConnectorViewModel)Element.DataContext;
        _editor.ActiveRetarget = this;
    }

    protected override void OnPointerMoved(PointerRoutedEventArgs e)
    {
        if (_editor is not { } editor || _source is not { } source)
            return;

        var position = editor.GetLocationInsideEditor(e);
        var target = editor.Settings.SnapRetarget ? FindTarget(position) : null;
        target?.UpdateAnchor();
        SetTarget(target);
        source.PreviewAnchor = target?.Anchor ?? position;
        e.Handled = true;
    }

    protected override void OnEnd(InputEventArgs e)
    {
        try
        {
            if (e.Kind == InputEventKind.PointerReleased && e.PointerArgs is { } pointer &&
                _editor is { } editor && _source is { } source &&
                FindTarget(editor.GetLocationInsideEditor(pointer))?.DataContext is ConnectorViewModel target)
            {
                source.Node.Graph.Schema.Rewire(source, target);
            }
        }
        finally
        {
            ClearPreview();
        }
    }

    protected override void OnCancel(InputEventArgs e) => ClearPreview();

    internal void Cancel() => OnInputReset();

    private Connector? FindTarget(Point location) =>
        Element.FindTargetConnector(location) is { } target && !ReferenceEquals(target, Element) ? target : null;

    private void ClearPreview()
    {
        SetTarget(null);
        if (_source is { } source)
            source.PreviewAnchor = null;
        if (_editor is { } editor)
            editor.ActiveRetarget = null;
        _source = null;
        _editor = null;
    }

    private void SetTarget(Connector? target)
    {
        if (ReferenceEquals(_target, target))
            return;
        if (_target != null)
            PendingConnection.SetIsOverElement(_target, false);
        _target = target;
        if (target != null)
            PendingConnection.SetIsOverElement(target, true);
    }
}

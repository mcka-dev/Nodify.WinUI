using System.Numerics;
using System.Windows.Input;
using Microsoft.UI.Xaml;
using Nodify.Events;
using Nodify.Interactivity;
using Windows.Foundation;

namespace Nodify;

public partial class Connector
{
    public static readonly DependencyProperty IsPendingConnectionProperty = DependencyProperty.Register(
        nameof(IsPendingConnection), typeof(bool), typeof(Connector), new PropertyMetadata(false));
    public static readonly DependencyProperty DisconnectCommandProperty = DependencyProperty.Register(
        nameof(DisconnectCommand), typeof(ICommand), typeof(Connector), new PropertyMetadata(null));

    private static readonly object StartedRoute = new();
    private static readonly object DragRoute = new();
    private static readonly object CompletedRoute = new();
    private Point _pendingEnd;
    private bool _changingPendingConnection;

    public static bool AllowPendingConnectionCancellation { get; set; } = true;

    public bool IsPendingConnection
    {
        get => (bool)GetValue(IsPendingConnectionProperty);
        protected set => SetValue(IsPendingConnectionProperty, value);
    }

    public ICommand? DisconnectCommand
    {
        get => (ICommand?)GetValue(DisconnectCommandProperty);
        set => SetValue(DisconnectCommandProperty, value);
    }

    internal ConnectorState.Connecting? ConnectingInput { get; set; }

    public event PendingConnectionEventHandler PendingConnectionStarted
    {
        add => AddPendingConnectionStartedHandler(this, value);
        remove => RemovePendingConnectionStartedHandler(this, value);
    }

    public event PendingConnectionEventHandler PendingConnectionDrag
    {
        add => AddPendingConnectionDragHandler(this, value);
        remove => RemovePendingConnectionDragHandler(this, value);
    }

    public event PendingConnectionEventHandler PendingConnectionCompleted
    {
        add => AddPendingConnectionCompletedHandler(this, value);
        remove => RemovePendingConnectionCompletedHandler(this, value);
    }

    public event ConnectorEventHandler Disconnect
    {
        add => AddDisconnectHandler(this, value);
        remove => RemoveDisconnectHandler(this, value);
    }

    public static void AddPendingConnectionStartedHandler(UIElement target, PendingConnectionEventHandler handler, bool handledEventsToo = false) =>
        EditorEventRoute<PendingConnectionEventArgs>.Add(target, handler.Invoke, handledEventsToo, StartedRoute);

    public static void RemovePendingConnectionStartedHandler(UIElement target, PendingConnectionEventHandler handler) =>
        EditorEventRoute<PendingConnectionEventArgs>.Remove(target, handler.Invoke, StartedRoute);

    public static void AddPendingConnectionDragHandler(UIElement target, PendingConnectionEventHandler handler, bool handledEventsToo = false) =>
        EditorEventRoute<PendingConnectionEventArgs>.Add(target, handler.Invoke, handledEventsToo, DragRoute);

    public static void RemovePendingConnectionDragHandler(UIElement target, PendingConnectionEventHandler handler) =>
        EditorEventRoute<PendingConnectionEventArgs>.Remove(target, handler.Invoke, DragRoute);

    public static void AddPendingConnectionCompletedHandler(UIElement target, PendingConnectionEventHandler handler, bool handledEventsToo = false) =>
        EditorEventRoute<PendingConnectionEventArgs>.Add(target, handler.Invoke, handledEventsToo, CompletedRoute);

    public static void RemovePendingConnectionCompletedHandler(UIElement target, PendingConnectionEventHandler handler) =>
        EditorEventRoute<PendingConnectionEventArgs>.Remove(target, handler.Invoke, CompletedRoute);

    public static void AddDisconnectHandler(UIElement target, ConnectorEventHandler handler, bool handledEventsToo = false) =>
        EditorEventRoute<ConnectorEventArgs>.Add(target, handler.Invoke, handledEventsToo);

    public static void RemoveDisconnectHandler(UIElement target, ConnectorEventHandler handler) =>
        EditorEventRoute<ConnectorEventArgs>.Remove(target, handler.Invoke);

    /// <summary>Starts a connection from this port's anchor.</summary>
    public void BeginConnecting() => BeginConnecting(Vector2.Zero);

    /// <summary>Starts a connection with the specified initial endpoint offset.</summary>
    public void BeginConnecting(Vector2 offset) => BeginConnectingCore(offset, FocusState == FocusState.Keyboard);

    internal void BeginConnectingCore(Vector2 offset, bool keyboard)
    {
        if (IsPendingConnection || _changingPendingConnection)
            return;

        var editor = Editor;
        if (editor != null && !editor.TryClaimPendingConnection(this))
            return;

        _changingPendingConnection = true;
        try
        {
            UpdateAnchor();
            _pendingEnd = new Point(Anchor.X + offset.X, Anchor.Y + offset.Y);
            var args = new PendingConnectionEventArgs(DataContext)
            {
                Anchor = Anchor,
                OriginalSource = this,
                IsKeyboardInitiated = keyboard
            };
            EditorEventRoute<PendingConnectionEventArgs>.Raise(this, args, StartedRoute);
            IsPendingConnection = !args.Canceled && Editor == editor;
        }
        finally
        {
            _changingPendingConnection = false;
            if (!IsPendingConnection)
                editor?.ReleasePendingConnection(this);
        }
    }

    /// <summary>Moves the pending endpoint by the given graph-space offset.</summary>
    public void UpdatePendingConnection(Vector2 offset) =>
        UpdatePendingConnection(new Point(_pendingEnd.X + offset.X, _pendingEnd.Y + offset.Y));

    /// <summary>Updates the endpoint in graph coordinates.</summary>
    public void UpdatePendingConnection(Point position)
    {
        if (!IsPendingConnection || _changingPendingConnection)
            return;

        _pendingEnd = position;
        var args = new PendingConnectionEventArgs(DataContext)
        {
            OriginalSource = this,
            Anchor = Anchor,
            OffsetX = position.X - Anchor.X,
            OffsetY = position.Y - Anchor.Y
        };
        EditorEventRoute<PendingConnectionEventArgs>.Raise(this, args, DragRoute);
    }

    public void EndConnecting()
    {
        if (IsPendingConnection)
            FinishConnecting(FindConnectionTarget(_pendingEnd)?.DataContext, canceled: false);
    }

    public void EndConnecting(Connector connector) => FinishConnecting(connector.DataContext, canceled: false);

    public void CancelConnecting()
    {
        if (AllowPendingConnectionCancellation)
            FinishConnecting(null, canceled: true);
        else
            EndConnecting();
    }

    internal void AbortConnecting() => FinishConnecting(null, canceled: true);

    private void FinishConnecting(object? target, bool canceled)
    {
        if (!IsPendingConnection || _changingPendingConnection)
            return;

        var editor = Editor;
        _changingPendingConnection = true;
        try
        {
            var args = new PendingConnectionEventArgs(DataContext)
            {
                OriginalSource = this,
                Anchor = Anchor,
                TargetConnector = target,
                Canceled = canceled
            };
            EditorEventRoute<PendingConnectionEventArgs>.Raise(this, args, CompletedRoute);
        }
        finally
        {
            _changingPendingConnection = false;
            ResetConnecting(editor);
        }
    }

    private void ResetConnecting(NodifyEditor? editor)
    {
        IsPendingConnection = false;
        _pendingEnd = Anchor;
        var input = ConnectingInput;
        ConnectingInput = null;
        input?.ClearSession();
        editor?.ReleasePendingConnection(this);
    }

    public Connector? FindTargetConnector(Point position) =>
        Editor is { } editor ? Nodify.PendingConnection.GetPotentialConnector(editor, position, true) as Connector : null;

    public FrameworkElement? FindConnectionTarget(Point position) =>
        Editor is { } editor
            ? Nodify.PendingConnection.GetPotentialConnector(editor, position, editor.PendingConnectionOverlay?.AllowOnlyConnectors ?? true)
            : null;

    public void RemoveConnections()
    {
        if (!IsConnected || IsPendingConnection)
            return;

        var args = new ConnectorEventArgs(DataContext) { OriginalSource = this, Anchor = Anchor };
        EditorEventRoute<ConnectorEventArgs>.Raise(this, args);
        if (!args.Handled && DisconnectCommand?.CanExecute(args.Connector) == true)
            DisconnectCommand.Execute(args.Connector);
    }
}

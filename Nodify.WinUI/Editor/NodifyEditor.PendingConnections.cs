using System.Collections.Generic;
using System.Windows.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Nodify.Events;
using Windows.Foundation;

namespace Nodify;

public partial class NodifyEditor
{
    public static readonly DependencyProperty PendingConnectionProperty = DependencyProperty.Register(
        nameof(PendingConnection), typeof(object), typeof(NodifyEditor), new PropertyMetadata(null));
    public static readonly DependencyProperty PendingConnectionTemplateProperty = DependencyProperty.Register(
        nameof(PendingConnectionTemplate), typeof(DataTemplate), typeof(NodifyEditor), new PropertyMetadata(null));
    public static readonly DependencyProperty PendingConnectionTemplateSelectorProperty = DependencyProperty.Register(
        nameof(PendingConnectionTemplateSelector), typeof(DataTemplateSelector), typeof(NodifyEditor), new PropertyMetadata(null));
    public static readonly DependencyProperty ConnectionStartedCommandProperty = DependencyProperty.Register(
        nameof(ConnectionStartedCommand), typeof(ICommand), typeof(NodifyEditor), new PropertyMetadata(null));
    public static readonly DependencyProperty ConnectionCompletedCommandProperty = DependencyProperty.Register(
        nameof(ConnectionCompletedCommand), typeof(ICommand), typeof(NodifyEditor), new PropertyMetadata(null));
    public static readonly DependencyProperty DisconnectConnectorCommandProperty = DependencyProperty.Register(
        nameof(DisconnectConnectorCommand), typeof(ICommand), typeof(NodifyEditor), new PropertyMetadata(null));

    public object? PendingConnection
    {
        get => GetValue(PendingConnectionProperty);
        set => SetValue(PendingConnectionProperty, value);
    }

    public DataTemplate? PendingConnectionTemplate
    {
        get => (DataTemplate?)GetValue(PendingConnectionTemplateProperty);
        set => SetValue(PendingConnectionTemplateProperty, value);
    }

    public DataTemplateSelector? PendingConnectionTemplateSelector
    {
        get => (DataTemplateSelector?)GetValue(PendingConnectionTemplateSelectorProperty);
        set => SetValue(PendingConnectionTemplateSelectorProperty, value);
    }

    public ICommand? ConnectionStartedCommand
    {
        get => (ICommand?)GetValue(ConnectionStartedCommandProperty);
        set => SetValue(ConnectionStartedCommandProperty, value);
    }

    public ICommand? ConnectionCompletedCommand
    {
        get => (ICommand?)GetValue(ConnectionCompletedCommandProperty);
        set => SetValue(ConnectionCompletedCommandProperty, value);
    }

    public ICommand? DisconnectConnectorCommand
    {
        get => (ICommand?)GetValue(DisconnectConnectorCommandProperty);
        set => SetValue(DisconnectConnectorCommandProperty, value);
    }

    internal PendingConnection? PendingConnectionOverlay { get; set; }
    internal Connector? PendingConnectionSource { get; private set; }
    internal bool IsConnectingInteractively => PendingConnectionSource?.ConnectingInput?.IsDragging == true;

    private void InitializePendingConnections()
    {
        Connector.AddDisconnectHandler(this, OnConnectorDisconnected);
        Connector.AddPendingConnectionStartedHandler(this, OnConnectionStarted);
        Connector.AddPendingConnectionCompletedHandler(this, OnConnectionCompleted);
        AddHandler(KeyUpEvent, new KeyEventHandler(OnPendingConnectionKeyUp), true);
    }

    private void OnPendingConnectionKeyUp(object sender, KeyRoutedEventArgs e)
    {
        if (!e.Handled && PendingConnectionOverlay?.TryCompleteWithHotKey(e.OriginalKey) == true)
            e.Handled = true;
    }

    internal bool TryClaimPendingConnection(Connector source)
    {
        if (PendingConnectionSource != null)
            return false;
        PendingConnectionSource = source;
        return true;
    }

    internal void ReleasePendingConnection(Connector source)
    {
        if (!ReferenceEquals(PendingConnectionSource, source))
            return;
        PendingConnectionSource = null;
        if (ReferenceEquals(_autoPanConnector, source))
            StopAutoPan();
        PendingConnectionOverlay?.ResetSession(source);
    }

    private void OnConnectorDisconnected(object? sender, ConnectorEventArgs e)
    {
        if (ReferenceEquals(e.Source?.Editor, this) && DisconnectConnectorCommand?.CanExecute(e.Connector) == true)
        {
            DisconnectConnectorCommand.Execute(e.Connector);
            e.Handled = true;
        }
    }

    private void OnConnectionStarted(object? sender, PendingConnectionEventArgs e)
    {
        if (e.Canceled || !ReferenceEquals(e.Source?.Editor, this) || ConnectionStartedCommand is not { } command)
            return;
        e.Canceled = !command.CanExecute(e.SourceConnector);
        if (!e.Canceled)
            command.Execute(e.SourceConnector);
    }

    private void OnConnectionCompleted(object? sender, PendingConnectionEventArgs e)
    {
        if (e.Canceled || !ReferenceEquals(e.Source?.Editor, this))
            return;
        var result = (SourceConnector: e.SourceConnector, TargetConnector: e.TargetConnector);
        if (ConnectionCompletedCommand?.CanExecute(result) == true)
            ConnectionCompletedCommand.Execute(result);
    }

    internal IEnumerable<Connector> GetConnectorsInViewport()
    {
        if (ItemsPanelRoot is not { } panel)
            yield break;

        var viewport = new Rect(ViewportLocation, ViewportSize);
        var stack = new Stack<DependencyObject>();
        stack.Push(panel);
        while (stack.Count > 0)
        {
            var current = stack.Pop();
            if (current is UIElement { Visibility: Visibility.Collapsed } or NodifyEditor)
                continue;
            if (current is Connector connector && ReferenceEquals(connector.Editor, this) && connector.IsLoaded &&
                connector.IsHitTestVisible && connector.IsEnabled && connector.Container is { } container &&
                container.IsSelectableInArea(viewport, isContained: false))
            {
                connector.UpdateAnchor();
                if (viewport.Contains(connector.Anchor))
                    yield return connector;
            }

            for (int i = VisualTreeHelper.GetChildrenCount(current) - 1; i >= 0; i--)
                stack.Push(VisualTreeHelper.GetChild(current, i));
        }
    }
}

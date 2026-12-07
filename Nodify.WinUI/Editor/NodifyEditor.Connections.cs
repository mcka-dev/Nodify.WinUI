using System.Collections;
using System.Windows.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Nodify.Events;

namespace Nodify;

[TemplatePart(Name = ElementConnectionsHost, Type = typeof(ConnectionsMultiSelector))]
public partial class NodifyEditor
{
    protected const string ElementConnectionsHost = "PART_ConnectionsHost";

    public static readonly DependencyProperty ConnectionsProperty = DependencyProperty.Register(
        nameof(Connections), typeof(IEnumerable), typeof(NodifyEditor), new PropertyMetadata(null));
    public static readonly DependencyProperty ConnectionTemplateProperty = DependencyProperty.Register(
        nameof(ConnectionTemplate), typeof(DataTemplate), typeof(NodifyEditor), new PropertyMetadata(null));
    public static readonly DependencyProperty ConnectionTemplateSelectorProperty = DependencyProperty.Register(
        nameof(ConnectionTemplateSelector), typeof(DataTemplateSelector), typeof(NodifyEditor), new PropertyMetadata(null));
    public static readonly DependencyProperty ConnectionContainerStyleProperty = DependencyProperty.Register(
        nameof(ConnectionContainerStyle), typeof(Style), typeof(NodifyEditor), new PropertyMetadata(null));
    public static readonly DependencyProperty SelectedConnectionsProperty = DependencyProperty.Register(
        nameof(SelectedConnections), typeof(IList), typeof(NodifyEditor), new PropertyMetadata(null));
    public static readonly DependencyProperty SelectedConnectionProperty = DependencyProperty.Register(
        nameof(SelectedConnection), typeof(object), typeof(NodifyEditor), new PropertyMetadata(null, OnSelectedConnectionChanged));
    public static readonly DependencyProperty CanSelectMultipleConnectionsProperty = DependencyProperty.Register(
        nameof(CanSelectMultipleConnections), typeof(bool), typeof(NodifyEditor), new PropertyMetadata(true));
    public static readonly DependencyProperty DisplayConnectionsOnTopProperty = DependencyProperty.Register(
        nameof(DisplayConnectionsOnTop), typeof(bool), typeof(NodifyEditor),
        new PropertyMetadata(false, (sender, _) => ((NodifyEditor)sender).UpdateConnectionLayerOrder()));
    public static readonly DependencyProperty RemoveConnectionCommandProperty = DependencyProperty.Register(
        nameof(RemoveConnectionCommand), typeof(ICommand), typeof(NodifyEditor), new PropertyMetadata(null));

    public IEnumerable? Connections
    {
        get => (IEnumerable?)GetValue(ConnectionsProperty);
        set => SetValue(ConnectionsProperty, value);
    }

    public DataTemplate? ConnectionTemplate
    {
        get => (DataTemplate?)GetValue(ConnectionTemplateProperty);
        set => SetValue(ConnectionTemplateProperty, value);
    }

    public DataTemplateSelector? ConnectionTemplateSelector
    {
        get => (DataTemplateSelector?)GetValue(ConnectionTemplateSelectorProperty);
        set => SetValue(ConnectionTemplateSelectorProperty, value);
    }

    public Style? ConnectionContainerStyle
    {
        get => (Style?)GetValue(ConnectionContainerStyleProperty);
        set => SetValue(ConnectionContainerStyleProperty, value);
    }

    public IList? SelectedConnections
    {
        get => (IList?)GetValue(SelectedConnectionsProperty);
        set => SetValue(SelectedConnectionsProperty, value);
    }

    public object? SelectedConnection
    {
        get => GetValue(SelectedConnectionProperty);
        set => SetValue(SelectedConnectionProperty, value);
    }

    public bool CanSelectMultipleConnections
    {
        get => (bool)GetValue(CanSelectMultipleConnectionsProperty);
        set => SetValue(CanSelectMultipleConnectionsProperty, value);
    }

    public bool DisplayConnectionsOnTop
    {
        get => (bool)GetValue(DisplayConnectionsOnTopProperty);
        set => SetValue(DisplayConnectionsOnTopProperty, value);
    }

    public ICommand? RemoveConnectionCommand
    {
        get => (ICommand?)GetValue(RemoveConnectionCommandProperty);
        set => SetValue(RemoveConnectionCommandProperty, value);
    }

    public ConnectionsMultiSelector? ConnectionsHost { get; private set; }
    private bool _updatingSelectedConnection;

    internal UIElement ConnectionCoordinateRoot => (UIElement?)ItemsHost ?? (UIElement?)ConnectionsHost ?? this;

    public void UnselectAllConnections() => ConnectionsHost?.UnselectAll();

    private void InitializeConnections() => BaseConnection.AddDisconnectHandler(this, OnConnectionDisconnect);

    private void AttachConnectionsHost()
    {
        var host = GetTemplateChild(ElementConnectionsHost) as ConnectionsMultiSelector;
        if (ReferenceEquals(host, ConnectionsHost))
            return;

        ConnectionsHost?.SetEditor(null);
        ConnectionsHost = host;
        if (host != null)
        {
            host.SetEditor(this);
            UpdateConnectionLayerOrder();
        }
        RefreshNavigationHosts();
    }

    private void UpdateConnectionLayerOrder()
    {
        if (ConnectionsHost is { } host)
            Canvas.SetZIndex(host, DisplayConnectionsOnTop ? 0 : -1);
    }

    private static void OnSelectedConnectionChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var editor = (NodifyEditor)sender;
        if (!editor._updatingSelectedConnection)
            editor.ConnectionsHost?.SelectModel(args.NewValue);
    }

    internal void UpdateSelectedConnection(object? model)
    {
        if (Equals(SelectedConnection, model))
            return;

        _updatingSelectedConnection = true;
        try
        {
            SelectedConnection = model;
        }
        finally
        {
            _updatingSelectedConnection = false;
        }
    }

    private void OnConnectionDisconnect(object? sender, ConnectionEventArgs args)
    {
        if (ReferenceEquals(args.Source?.Editor, this))
            OnRemoveConnection(args.Connection);
    }

    protected void OnRemoveConnection(object? model) => TryRemoveConnection(model);

    internal bool TryRemoveConnection(object? model)
    {
        if (RemoveConnectionCommand is not { } command || !command.CanExecute(model))
            return false;
        command.Execute(model);
        return true;
    }
}

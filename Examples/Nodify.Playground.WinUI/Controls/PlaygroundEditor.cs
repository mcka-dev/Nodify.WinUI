using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Nodify.Interactivity;

namespace Nodify.Playground.WinUI;

public sealed class PlaygroundEditor : NodifyEditor
{
    private Connector? _pendingSource;

    static PlaygroundEditor()
    {
        EnableCuttingLinePreview = true;
        InputProcessor.Shared<Connector>.ReplaceHandlerFactory<ConnectorState.Connecting>(port => new PlaygroundConnecting(port));
        InputProcessor.Shared<Connector>.RegisterHandlerFactory(port => new RetargetConnections(port));
    }

    public PlaygroundEditor()
    {
        Connector.AddPendingConnectionStartedHandler(this, (_, args) =>
        {
            if (ReferenceEquals(args.Source?.Editor, this))
                _pendingSource = args.Source;
        }, handledEventsToo: true);
        Connector.AddPendingConnectionCompletedHandler(this, (_, args) =>
        {
            if (ReferenceEquals(args.Source, _pendingSource))
                _pendingSource = null;
        }, handledEventsToo: true);
    }

    internal PlaygroundViewModel Settings { get; set; } = null!;
    internal RetargetConnections? ActiveRetarget { get; set; }
    public bool IsRetargeting => ActiveRetarget != null;
    internal bool IsMakingConnection => _pendingSource?.IsPendingConnection == true;

    internal void CancelRetarget() => ActiveRetarget?.Cancel();

    internal void CancelConnectionGestures()
    {
        CancelRetarget();
        _pendingSource?.CancelConnecting();
    }

    internal void ApplyNodeTemplates(DataTemplateSelector selector)
    {
        CancelRetarget();
        ItemTemplateSelector = selector;
        foreach (var item in Items)
        {
            if (ContainerFromItem(item) is ItemContainer container)
                container.ContentTemplate = selector.SelectTemplate(item, container);
        }
    }

    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        if (element is ItemContainer container && item is NodeViewModel node)
        {
            container.ContentTemplate = ItemTemplateSelector?.SelectTemplate(node, container) ?? ItemTemplate;
            container.SetBinding(ItemContainer.IsSelectableProperty, SettingBinding(nameof(PlaygroundEditorSettings.SelectableNodes)));
            container.SetBinding(ItemContainer.IsDraggableProperty, SettingBinding(nameof(PlaygroundEditorSettings.DraggableNodes)));
            container.SetBinding(ItemContainer.LocationProperty, new Binding
            {
                Source = node,
                Path = new PropertyPath(nameof(NodeViewModel.Location)),
                Mode = BindingMode.TwoWay
            });
        }
    }

    private Binding SettingBinding(string property) => new()
    {
        Source = Settings.EditorSettings,
        Path = new PropertyPath(property)
    };

    protected override void ClearContainerForItemOverride(DependencyObject element, object item)
    {
        if (element is ItemContainer container)
        {
            container.ClearValue(ItemContainer.IsSelectableProperty);
            container.ClearValue(ItemContainer.IsDraggableProperty);
            container.ClearValue(ContentControl.ContentTemplateProperty);
            container.ClearValue(ItemContainer.LocationProperty);
        }
        base.ClearContainerForItemOverride(element, item);
    }
}

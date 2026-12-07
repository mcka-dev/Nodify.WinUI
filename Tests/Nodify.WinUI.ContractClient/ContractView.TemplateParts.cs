using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Markup;
using Nodify;
using Windows.Foundation;
using ItemContainer = Nodify.ItemContainer;

namespace ContractClient;

public sealed partial class ContractView
{
    private async Task VerifyTemplatePartsAsync()
    {
        var first = new TemplateProbeModel("first edge", new Point(-12, 16));
        var second = new TemplateProbeModel("second edge", new Point(32, -8));
        var editor = new BoundNodeEditor
        {
            Width = 260,
            Height = 146,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            DataContext = first,
            DisableAutoPanning = true,
            ItemTemplate = (DataTemplate)ReadTemplateMarkup("""
                <DataTemplate {0}>
                    <nodify:Connector Width="24" Height="18" IsConnected="True" />
                </DataTemplate>
                """),
            ConnectionTemplate = (DataTemplate)ReadTemplateMarkup("""
                <DataTemplate {0}>
                    <nodify:LineConnection nodify:BaseConnection.IsSelectable="True"
                                           Source="10,24"
                                           Target="120,60"
                                           Text="{Binding}" />
                </DataTemplate>
                """)
        };
        editor.SetBinding(ItemsControl.ItemsSourceProperty, ContextBinding(nameof(TemplateProbeModel.Nodes)));
        editor.SetBinding(NodifyEditor.ConnectionsProperty, ContextBinding(nameof(TemplateProbeModel.Edges)));
        editor.SetBinding(NodifyEditor.SelectedConnectionsProperty, ContextBinding(nameof(TemplateProbeModel.SelectedEdges)));
        Host.Children.Add(editor);
        try
        {
            await WaitForAsync(() => HasScene(first), "Initial editor templates, bindings and selection");
            var oldConnections = editor.ConnectionsHost!;
            var oldPanel = editor.ItemsPanelRoot;
            var oldViewport = FindVisual<FrameworkElement>(editor, element => element.Name == "PART_Viewport");
            var oldPending = FindVisual<PendingConnection>(editor, _ => true);
            var oldPort = GetPort(first);
            int oldStarts = 0;
            oldPending.StartedCommand = new RelayCommand(() => oldStarts++);
            oldPort.BeginConnecting();
            Require(oldStarts == 1 && oldPending.IsVisible, "The original template did not provide its pending overlay.");

            var reduced = (ControlTemplate)ReadTemplateMarkup("""
                <ControlTemplate {0} TargetType="nodify:NodifyEditor">
                    <Grid x:Name="PART_Viewport">
                        <ItemsPresenter Margin="12,8,0,0"
                                        RenderTransform="{TemplateBinding ViewportTransform}" />
                        <Border x:Name="PART_ConnectionsHost"
                                IsHitTestVisible="False" />
                    </Grid>
                </ControlTemplate>
                """);
            editor.Template = reduced;
            editor.ApplyTemplate();
            editor.UpdateLayout();
            await WaitForAsync(() => editor.ConnectionsHost == null && !oldPending.IsLoaded && editor.ItemsPanelRoot != null
                && !ReferenceEquals(editor.ItemsPanelRoot, oldPanel), "Apply a reduced template and unload its replaced parts");
            Require(oldViewport.Clip == null && oldConnections.Editor == null && !oldPort.IsPendingConnection &&
                first.SelectedEdges.SequenceEqual(new[] { "first edge" }),
                $"After retemplate: old clip={oldViewport.Clip != null}, old owner={oldConnections.Editor != null}, " +
                $"old port pending={oldPort.IsPendingConnection}, selected={string.Join(", ", first.SelectedEdges)}.");
            oldConnections.UnselectAll();
            Require(first.SelectedEdges.Count == 1, "The detached host changed the live selected-connections source.");
            var node = (ItemContainer)editor.ContainerFromItem(first.Nodes[0]);
            double pixel = 1 / editor.XamlRoot.RasterizationScale;
            var origin = node.TransformToVisual(editor).TransformPoint(default);
            CheckPoint(origin, 0, 24, "Reduced template keeps inset graph coordinates", pixel);
            CheckPoint(editor.GetLocationInsideEditor(origin, editor), -12, 16, "Reduced template inverse coordinates", pixel);
            Console.WriteLine("PASS editor optional parts, coordinate fallback and retired visual host isolation");

            editor.ClearValue(Control.TemplateProperty);
            editor.ApplyTemplate();
            editor.UpdateLayout();
            await WaitForAsync(() => HasScene(first) && !ReferenceEquals(editor.ConnectionsHost, oldConnections),
                "Restore default template and selected model");
            editor.DataContext = second;
            await WaitForAsync(() => HasScene(second), "Template content, selection and bindings after DataContext replacement");
            first.SelectedEdges.Clear();
            first.Nodes[0].Location = new Point(220, 180);
            Require(HasScene(second), "The old model still updated the retemplated editor.");

            var newPort = GetPort(second);
            var restoredPending = FindVisual<PendingConnection>(editor, _ => true);
            int restoredStarts = 0;
            restoredPending.StartedCommand = new RelayCommand(() => restoredStarts++);
            newPort.BeginConnecting();
            Require(restoredStarts == 1 && oldStarts == 1 && restoredPending.IsVisible, "Both pending overlays handled the same gesture.");
            second.Nodes.Clear();
            await WaitForAsync(() => !newPort.IsPendingConnection && !restoredPending.IsVisible, "Unloading the source closes the restored overlay");
            Console.WriteLine("PASS editor retemplate, DataContext swap, preserved selection and pending teardown");

            bool HasScene(TemplateProbeModel model) =>
                editor.ContainerFromItem(model.Nodes[0]) is ItemContainer container && container.IsLoaded &&
                container.Location == model.Nodes[0].Location &&
                editor.ConnectionsHost?.ContainerFromItem(model.Edges[0]) is ConnectionContainer
                    { IsSelected: true, Connection: LineConnection connection } &&
                connection.IsLoaded && Equals(connection.Text, model.Edges[0]) &&
                Equals(editor.SelectedConnection, model.Edges[0]);

            Connector GetPort(TemplateProbeModel model) =>
                FindVisual<Connector>((ItemContainer)editor.ContainerFromItem(model.Nodes[0]), _ => true);
        }
        finally
        {
            Host.Children.Remove(editor);
        }
    }

    private static object ReadTemplateMarkup(string markup) => XamlReader.Load(markup.Replace("{0}", """
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:nodify="using:Nodify"
        """));

    private static Binding ContextBinding(string property) => new() { Path = new PropertyPath(property) };
}

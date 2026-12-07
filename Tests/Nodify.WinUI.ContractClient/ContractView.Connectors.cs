using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Nodify;
using Windows.Foundation;
using ItemContainer = Nodify.ItemContainer;

namespace ContractClient;

public sealed partial class ContractView
{
    private async Task VerifyConnectorsAsync()
    {
        Require(!Connector.EnableOptimizations && Connector.OptimizeMinimumSelectedItems == 100 && Connector.OptimizeSafeZone == 1000,
            "The default connector optimization contract changed.");
        var editor = new NodifyEditor
        {
            Width = 320,
            Height = 160,
            GridCellSize = 1,
            ViewportZoom = 2,
            UseLayoutRounding = false,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            DisableAutoPanning = true
        };
        var plain = new Connector { IsConnected = true };
        var port = new NodeInput { Width = 80, Height = 32, IsConnected = true, Template = CreatePortTemplate(24) };
        var plainAnchor = new NodeViewModel();
        plain.SetBinding(Connector.AnchorProperty, new Binding
        {
            Source = plainAnchor,
            Mode = BindingMode.TwoWay,
            Path = new PropertyPath(nameof(NodeViewModel.Location))
        });
        var plainItem = new ItemContainer { Content = plain, Location = new Point(32, 16) };
        var portItem = new ItemContainer { Content = port, Location = new Point(48, 24) };
        editor.Items.Add(plainItem);
        editor.Items.Add(portItem);
        Host.Children.Add(editor);
        try
        {
            try
            {
                await WaitForAsync(() => Near(plain.Anchor, new Point(39, 23)) && Near(port.Anchor, new Point(78, 38)),
                    "Initial center for a standalone Connector and a displaced PART_Connector");
            }
            catch (TimeoutException ex)
            {
                throw new InvalidOperationException($"{ex.Message}. Editor loaded={editor.IsLoaded}, raster scale={editor.XamlRoot?.RasterizationScale}. " +
                    $"{Describe(plain, plainItem)}. {Describe(port, portItem)}.", ex);
            }
            Require(plain.Container == plainItem && port.Container == portItem && port.Editor == editor,
                "Connector ownership did not follow the item visual tree.");

            plain.Width = 22;
            await WaitForAnchorAsync(plain, new Point(43, 23), "Connector self-center after resize");
            Require(Near(plainAnchor.Location, new Point(43, 23)), "Anchor was not sent to the TwoWay binding source.");
            var part = FindVisual<FrameworkElement>(port, element => element.Name == "PART_Connector");
            int layoutUpdates = 0;
            port.LayoutUpdated += (_, _) => layoutUpdates++;
            Canvas.SetLeft(part, 30);
            try
            {
                await WaitForAsync(() => Near(port.Anchor, new Point(84, 38)), "Anchor after arranging the template part at a new position");
            }
            catch (TimeoutException ex)
            {
                throw new InvalidOperationException($"{ex.Message}. Anchor={port.Anchor}, layout passes={layoutUpdates}, Left={Canvas.GetLeft(part)}, " +
                    $"part origin={part.TransformToVisual(port).TransformPoint(default)}, part size={part.RenderSize}.", ex);
            }
            port.Template = CreatePortTemplate(12);
            await WaitForAnchorAsync(port, new Point(66, 38), "Anchor after reapplying a custom template");

            port.IsConnected = false;
            portItem.Location = new Point(60, 38);
            editor.UpdateLayout();
            Require(Near(port.Anchor, new Point(66, 38)), "A disconnected port tracked its parent.");
            port.UpdateAnchor();
            Require(Near(port.Anchor, new Point(78, 52)), "Explicit UpdateAnchor was gated on IsConnected.");
            portItem.Location = new Point(62, 40);
            port.IsConnected = true;
            Require(Near(port.Anchor, new Point(80, 54)), "Reconnecting did not refresh the committed anchor.");

            plainItem.IsSelected = true;
            portItem.IsSelected = true;
            editor.BeginDragging();
            editor.UpdateDragging(new Point(8, 12));
            Require(portItem.Location == new Point(62, 40) && Near(port.Anchor, new Point(88, 66)) &&
                Near(plain.Anchor, new Point(51, 35)), "Optimized group drag moved the anchors incorrectly during preview.");
            editor.EndDragging();
            Require(portItem.Location == new Point(70, 52) && Near(port.Anchor, new Point(88, 66)),
                "Committing group drag changed the preview anchor.");
            editor.BeginDragging();
            editor.UpdateDragging(new Point(5, 5));
            editor.CancelDragging();
            Require(Near(port.Anchor, new Point(88, 66)), "Canceling group drag did not restore the anchor.");

            Connector.EnableOptimizations = true;
            Connector.OptimizeMinimumSelectedItems = 2;
            Connector.OptimizeSafeZone = 40;
            portItem.IsSelected = false;
            Require(editor.SelectedContainersCount == 1, "Connector probe failed to establish the selection below the threshold.");
            portItem.Location = new Point(-40, 0);
            Require(Near(port.Anchor, new Point(-22, 14)), "An offscreen port froze below the selection threshold.");

            portItem.IsSelected = true;
            Require(editor.SelectedContainersCount == 2, "Connector probe failed to establish the selection at the threshold.");
            portItem.Location = new Point(-20, 0);
            Require(Near(port.Anchor, new Point(-2, 14)), "The safe-zone boundary was excluded at zoom 2.");
            portItem.Location = new Point(-21, 0);
            Require(Near(port.Anchor, new Point(-2, 14)), "The port updated just outside the safe zone at the selection threshold.");
            editor.ViewportLocation = new Point(-1, 0);
            Require(Near(port.Anchor, new Point(-3, 14)), "Viewport movement did not recover the deferred anchor.");

            portItem.Location = new Point(-100, 0);
            port.UpdateAnchor();
            Require(Near(port.Anchor, new Point(-82, 14)), "Explicit UpdateAnchor did not bypass the viewport optimization.");

            Connector.EnableOptimizations = false;
            portItem.Content = null;
            await WaitForAsync(() => !port.IsLoaded && port.Container == null && port.Editor == null, "Connector detached on unload");
            var unloadedAnchor = port.Anchor;
            Require(Near(unloadedAnchor, new Point(-82, 14)), $"Unloading changed the port anchor to {unloadedAnchor}.");
            portItem.Location = new Point(99, 99);
            Require(Near(port.Anchor, unloadedAnchor), $"An unloaded port changed from {unloadedAnchor} to {port.Anchor} after its old item moved.");
            var movedItem = new ItemContainer { Content = port, Location = new Point(25, 30) };
            editor.Items.Add(movedItem);
            await WaitForAsync(() => port.IsLoaded && port.Container == movedItem && Near(port.Anchor, new Point(43, 44)),
                "Connector anchor after loading into a different item");

            Console.WriteLine("PASS connector anchors: self and PART_Connector, layout and retemplate, preview/commit/cancel, load/unload, count and zoomed safe-zone boundaries");
        }
        finally
        {
            Connector.EnableOptimizations = false;
            Connector.OptimizeMinimumSelectedItems = 100;
            Connector.OptimizeSafeZone = 1000;
            Host.Children.Remove(editor);
        }

        static bool Near(Point actual, Point expected) =>
            Math.Abs(actual.X - expected.X) <= 0.001 && Math.Abs(actual.Y - expected.Y) <= 0.001;

        static async Task WaitForAnchorAsync(Connector connector, Point expected, string operation)
        {
            try
            {
                await WaitForAsync(() => Near(connector.Anchor, expected), operation);
            }
            catch (TimeoutException ex)
            {
                throw new InvalidOperationException($"{ex.Message}. Expected {expected}, got {connector.Anchor}.", ex);
            }
        }

        string Describe(Connector connector, ItemContainer item) =>
            $"{connector.GetType().Name}: anchor={connector.Anchor}, loaded={connector.IsLoaded}, connected={connector.IsConnected}, " +
            $"container={connector.Container == item}, editor={connector.Editor == editor}, parent={VisualTreeHelper.GetParent(connector)?.GetType().Name}, " +
            $"render={connector.RenderSize}, desired={connector.DesiredSize}, item loaded={item.IsLoaded}, render={item.RenderSize}, " +
            $"desired={item.DesiredSize}, location={item.Location}, template={connector.Template != null}";
    }

    private static ControlTemplate CreatePortTemplate(int left) => (ControlTemplate)XamlReader.Load($$"""
        <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                         xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                         xmlns:nodify="using:Nodify"
                         TargetType="nodify:NodeInput">
            <Canvas>
                <Border x:Name="PART_Connector"
                        Canvas.Left="{{left}}"
                        Canvas.Top="10"
                        Width="12"
                        Height="8"
                        Background="Black" />
            </Canvas>
        </ControlTemplate>
        """);
}

using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Nodify;
using Nodify.Shapes.Canvas;
using Nodify.Shapes.WinUI;
using Windows.Foundation;
using Windows.Storage.Streams;
using ItemContainer = Nodify.ItemContainer;

namespace ContractClient;

public sealed partial class ContractView
{
    private static async Task VerifyLongShapesConnectionAsync(Window window, ShapesWorkspace workspace,
        ShapeViewModel sourceShape, ShapeViewModel targetShape)
    {
        var editor = workspace.GraphEditor;
        var model = workspace.Model;
        var overlay = FindVisual<PendingConnection>(editor, _ => true);
        var originalStroke = overlay.Stroke;
        double originalStrokeThickness = overlay.StrokeThickness;
        var originalLocation = targetShape.Location;
        var originalViewport = editor.ViewportLocation;
        double originalZoom = editor.ViewportZoom;
        bool originalAutoPanDisabled = editor.DisableAutoPanning;

        var sourceContainer = (ItemContainer)editor.ContainerFromItem(sourceShape);
        var targetContainer = (ItemContainer)editor.ContainerFromItem(targetShape);
        var source = FindVisual<Connector>(sourceContainer,
            port => ReferenceEquals(port.DataContext, sourceShape.RightConnector));
        var target = FindVisual<Connector>(targetContainer,
            port => ReferenceEquals(port.DataContext, targetShape.LeftConnector));
        int initialCount = model.Connections.Count;
        try
        {
            model.SelectedShapes.Add(sourceShape);
            model.SelectedShapes.Add(targetShape);
            editor.ViewportZoom = 0.35;
            editor.ViewportLocation = default;
            targetShape.Location = new Point(editor.ActualWidth * 2.1, editor.ActualHeight * 1.4);
            await WaitForAsync(() => targetContainer.Location == targetShape.Location, "Move the long connection target");
            editor.UpdateLayout();
            source.UpdateAnchor();
            target.UpdateAnchor();
            Require(target.Anchor.X > editor.ActualWidth && target.Anchor.Y > editor.ActualHeight,
                "The target must be beyond the unscaled layout bounds.");
            overlay.Stroke = new SolidColorBrush(Colors.Magenta);
            overlay.StrokeThickness = 10;

            var from = NativePointer.ToScreen(window, source, new Point(source.ActualWidth / 2, source.ActualHeight / 2));
            var to = NativePointer.ToScreen(window, target, new Point(target.ActualWidth / 2, target.ActualHeight / 2));
            await NativePointer.DragAsync(window, from, to, middleButton: false,
                () => source.IsPendingConnection && overlay.IsVisible,
                () => PendingConnection.GetIsOverElement(target) && overlay.TargetAnchor == target.Anchor,
                async () =>
                {
                    var path = FindVisual<LineConnection>(overlay, _ => true);
                    Require(path.Target == target.Anchor, "The rendered connection template did not receive the target anchor.");
                    await CheckRenderedEndpointAsync(editor, overlay.SourceAnchor, overlay.TargetAnchor);
                }, settleCursor: true);
            Require(model.Connections.Count == initialCount + 1 &&
                ReferenceEquals(model.Connections.Last().Source, sourceShape.RightConnector) &&
                ReferenceEquals(model.Connections.Last().Target, targetShape.LeftConnector),
                "Releasing the mouse at the far port must create exactly one connection.");
            Require(!overlay.IsVisible && (source.PointerCaptures?.Count ?? 0) == 0,
                "Completion must hide the preview and release capture.");
            Console.WriteLine("PASS Shapes: native long connection at 35% renders to the far visible port and completes");

            editor.DisableAutoPanning = false;
            var edgePosition = new Point(4, editor.ActualHeight * 0.62);
            var screenEdge = NativePointer.ToScreen(window, editor, edgePosition);
            var beforeAutoPan = editor.ViewportLocation;
            await NativePointer.DragAsync(window, from, screenEdge, middleButton: false,
                () => source.IsPendingConnection && overlay.IsVisible,
                () => editor.ViewportLocation.X < beforeAutoPan.X - 20,
                async () =>
                {
                    var graphPosition = editor.GetLocationInsideEditor(edgePosition, editor);
                    double tolerance = 2 / editor.ViewportZoom;
                    Require(Math.Abs(overlay.TargetAnchor.X - graphPosition.X) < tolerance &&
                        Math.Abs(overlay.TargetAnchor.Y - graphPosition.Y) < tolerance,
                        "Auto-pan must update the pending endpoint under the stationary pointer.");

                    editor.DisableAutoPanning = true;
                    var pausedAt = editor.ViewportLocation;
                    await Task.Delay(100);
                    Require(editor.ViewportLocation == pausedAt, "DisableAutoPanning must stop connection auto-pan.");
                    editor.DisableAutoPanning = false;
                    await WaitForAsync(() => editor.ViewportLocation.X < pausedAt.X,
                        "Resume auto-pan while the connector still holds the pointer");
                }, settleCursor: true);
            var afterRelease = editor.ViewportLocation;
            await Task.Delay(100);
            Require(!overlay.IsVisible && (source.PointerCaptures?.Count ?? 0) == 0 &&
                editor.ViewportLocation == afterRelease && model.Connections.Count == initialCount + 1,
                "Releasing over empty canvas must stop auto-pan and leave the graph unchanged.");
            Console.WriteLine("PASS Shapes: held pending connection auto-pans at the edge, honors disable and stops on release");
        }
        finally
        {
            if (model.Connections.Count == initialCount + 1 &&
                ReferenceEquals(model.Connections.Last().Target, targetShape.LeftConnector))
                model.UndoCommand.Execute(null);
            targetShape.Location = originalLocation;
            editor.DisableAutoPanning = originalAutoPanDisabled;
            editor.ViewportZoom = originalZoom;
            editor.ViewportLocation = originalViewport;
            overlay.Stroke = originalStroke;
            overlay.StrokeThickness = originalStrokeThickness;
            model.SelectedShapes.Clear();
        }
    }

    private static async Task CheckRenderedEndpointAsync(ShapesEditor editor, Point source, Point target)
    {
        // Sample the dashed stroke near the end, past the unscaled layout bounds.
        var bitmap = new RenderTargetBitmap();
        await bitmap.RenderAsync(editor);
        using var reader = DataReader.FromBuffer(await bitmap.GetPixelsAsync());
        var pixels = new byte[reader.UnconsumedBufferLength];
        reader.ReadBytes(pixels);
        double scaleX = bitmap.PixelWidth / editor.ActualWidth;
        double scaleY = bitmap.PixelHeight / editor.ActualHeight;
        for (int step = 80; step <= 96; step++)
        {
            double t = step / 100d;
            double x = (source.X + (target.X - source.X) * t - editor.ViewportLocation.X) * editor.ViewportZoom;
            double y = (source.Y + (target.Y - source.Y) * t - editor.ViewportLocation.Y) * editor.ViewportZoom;
            int centerX = (int)Math.Round(x * scaleX);
            int centerY = (int)Math.Round(y * scaleY);
            for (int iy = centerY - 2; iy <= centerY + 2; iy++)
                for (int ix = centerX - 2; ix <= centerX + 2; ix++)
                {
                    if (ix < 0 || iy < 0 || ix >= bitmap.PixelWidth || iy >= bitmap.PixelHeight)
                        continue;
                    int pixel = 4 * (iy * bitmap.PixelWidth + ix);
                    if (pixels[pixel] > 170 && pixels[pixel + 1] < 105 && pixels[pixel + 2] > 170)
                        return;
                }
        }
        throw new InvalidOperationException($"The pending stroke was clipped before the visible endpoint {target}.");
    }
}

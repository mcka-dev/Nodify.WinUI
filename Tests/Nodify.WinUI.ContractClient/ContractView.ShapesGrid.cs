using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Nodify.Shapes.WinUI;
using Windows.Foundation;
using Windows.Storage.Streams;
using GridPath = Microsoft.UI.Xaml.Shapes.Path;

namespace ContractClient;

public sealed partial class ContractView
{
    private static async Task VerifyShapesGridAsync(ShapesWorkspace workspace)
    {
        var editor = workspace.GraphEditor;
        var surface = FindVisual<Grid>(workspace, grid => grid.Name == "CanvasSurface");
        var layer = FindVisual<Canvas>(workspace, canvas => canvas.Name == "GridLayer");
        var dots = FindVisual<GridPath>(layer, path => path.Name == "GridDots");
        await WaitForAsync(() => dots.Data != null && layer.ActualWidth > 420, "Draw the dots on the first layout");
        Require(surface.Background is SolidColorBrush { Color: { R: 10, G: 23, B: 42, A: 255 } } &&
            !layer.IsHitTestVisible && layer.Clip is RectangleGeometry clip &&
            clip.Rect.Width == layer.ActualWidth && clip.Rect.Height == layer.ActualHeight,
            "The original navy background and clipped dots must cover the canvas without intercepting input.");

        Point originalLocation = editor.ViewportLocation;
        double originalZoom = editor.ViewportZoom;
        var geometry = dots.Data;
        try
        {
            await CheckDotsAsync(surface, editor.ViewportLocation, editor.ViewportZoom);

            for (int step = 1; step <= 120; step++)
                editor.ViewportLocation = new Point(-step * 0.25, step * 0.125);
            editor.ViewportZoom = 1.25;
            editor.ViewportLocation = new Point(-37, 13);
            Require(ReferenceEquals(dots.Data, geometry), "Panning and zooming in must reuse the grid geometry.");
            await CheckDotsAsync(surface, editor.ViewportLocation, editor.ViewportZoom);
        }
        finally
        {
            editor.ViewportZoom = originalZoom;
            editor.ViewportLocation = originalLocation;
        }
        Console.WriteLine("PASS Shapes: navy canvas and visible 30-unit dots at startup, pan and zoom with cached geometry");
    }

    private static async Task CheckDotsAsync(Grid surface, Point location, double zoom)
    {
        var bitmap = new RenderTargetBitmap();
        await bitmap.RenderAsync(surface);
        using var reader = DataReader.FromBuffer(await bitmap.GetPixelsAsync());
        var pixels = new byte[reader.UnconsumedBufferLength];
        reader.ReadBytes(pixels);
        double scaleX = bitmap.PixelWidth / surface.ActualWidth;
        double scaleY = bitmap.PixelHeight / surface.ActualHeight;
        double x = (30 - location.X % 30) * zoom;
        double y = (30 - location.Y % 30) * zoom;
        double spacing = 30 * zoom;
        Require(HasDot(x, y) && HasDot(x + spacing, y) && HasDot(x, y + spacing) &&
            !HasDot(x + spacing / 2, y) && !HasDot(x, y + spacing / 2),
            $"Expected isolated dots in both directions at {x},{y}, spaced by {spacing}.");

        bool HasDot(double x, double y)
        {
            int centerX = (int)Math.Round(x * scaleX);
            int centerY = (int)Math.Round(y * scaleY);
            for (int iy = centerY - 2; iy <= centerY + 2; iy++)
                for (int ix = centerX - 2; ix <= centerX + 2; ix++)
                    if (pixels[4 * (iy * bitmap.PixelWidth + ix) + 2] > 34)
                        return true;

            return false;
        }
    }
}

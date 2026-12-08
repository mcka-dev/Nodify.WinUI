using Microsoft.UI.Xaml;
using Nodify;
using Nodify.Shapes.WinUI;
using Windows.Foundation;
using Windows.Win32.UI.Input.KeyboardAndMouse;
using ItemContainer = Nodify.ItemContainer;

namespace ContractClient;

public sealed partial class ContractView
{
    private static async Task VerifyShapesPalettePlacementAsync(ShapesWorkspace workspace, ItemContainer ellipse)
    {
        var editor = workspace.GraphEditor;
        var model = workspace.Model;
        var previous = model.SelectedShapes.Single();
        var location = editor.ViewportLocation;
        double originalZoom = editor.ViewportZoom;
        editor.Select(ellipse);
        var container = (DecoratorContainer)editor.DecoratorsHost!.ContainerFromItem(model.ShapeToolbar);
        var palette = FindVisual<ShapePalette>(container, _ => true);
        try
        {
            foreach (double zoom in new[] { 0.25, 1, 2 })
            {
                editor.ViewportZoom = zoom;
                await CheckGap(100, above: true);
                await CheckGap(8, above: false);
            }
        }
        finally
        {
            editor.ViewportZoom = originalZoom;
            editor.ViewportLocation = location;
            editor.Select((ItemContainer)editor.ContainerFromItem(previous));
        }
        Console.WriteLine("PASS Shapes: ellipse palette stays 4 DIP above or below the figure at 25%, 100%, 200%");

        async Task CheckGap(double top, bool above)
        {
            double zoom = editor.ViewportZoom;
            editor.ViewportLocation = new Point(ellipse.Location.X - 80 / zoom, ellipse.Location.Y - top / zoom);
            await WaitForAsync(() =>
            {
                editor.UpdateLayout();
                var bounds = ellipse.TransformToVisual(editor).TransformBounds(new Rect(default, ellipse.RenderSize));
                var colors = palette.TransformToVisual(editor).TransformBounds(new Rect(default, palette.RenderSize));
                double gap = above ? bounds.Top - colors.Bottom : colors.Top - bounds.Bottom;
                return colors.Height > 0 && Math.Abs(gap - 4) <= 1 && Math.Abs(bounds.Left - colors.Left) <= 1;
            }, $"Palette gap and left alignment at zoom {zoom}, above={above}");
        }
    }

    private static async Task VerifyShapesCutAsync(Window window, ShapesWorkspace workspace)
    {
        var editor = workspace.GraphEditor;
        var model = workspace.Model;
        var original = model.Connections.ToArray();
        var from = NativePointer.ToScreen(window, editor, new Point(290, 95));
        var to = NativePointer.ToScreen(window, editor, new Point(290, 150));
        var line = FindVisual<CuttingLine>(editor, element => element.Name == "PART_CuttingLine");
        bool Started() => editor.IsCutting && line.Visibility == Visibility.Visible;
        bool Moved() => editor.CuttingLineEnd.Y > 145;

        await NativePointer.CutAsync(window, from, to, Started, Moved,
            () => NativePointer.PressKeyAsync(window, to, VIRTUAL_KEY.VK_ESCAPE, null,
                () => !editor.IsCutting, "Cancel cutting in Shapes"));
        Require(original.SequenceEqual(model.Connections), "Canceling a cut must preserve all connections.");
        await NativePointer.CutAsync(window, from, to, Started, Moved);
        await WaitForAsync(() => original.Skip(1).SequenceEqual(model.Connections), "Cut only the crossed Shapes connection");
        model.UndoCommand.Execute(null);
        Require(original.SequenceEqual(model.Connections), "Undo must restore the cut connection in its original position.");
        model.RedoCommand.Execute(null);
        Require(original.Skip(1).SequenceEqual(model.Connections), "Redo must remove the same connection.");
        model.UndoCommand.Execute(null);
        Console.WriteLine("PASS Shapes: native cutting line, Escape, cut, Undo and Redo on the original connection");
    }
}

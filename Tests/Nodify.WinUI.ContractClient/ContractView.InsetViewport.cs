using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Nodify;
using Nodify.Events;
using Windows.Foundation;
using ItemContainer = Nodify.ItemContainer;

namespace ContractClient;

public sealed partial class ContractView
{
    private async Task VerifyInsetViewportAsync()
    {
        var editor = new NodifyEditor
        {
            Width = 200,
            Height = 120,
            Template = (ControlTemplate)Resources["InsetViewportTemplate"]
        };
        var node = new ItemContainer { Width = 20, Height = 10, Location = new Point(37, 22) };
        editor.Items.Add(node);
        var border = new Border { Child = editor };
        Host.Children.Add(border);
        try
        {
            await WaitForAsync(() => node.ActualWidth == 20 && editor.ItemsExtent.Width == 20, "inset presenter layout");
            double pixel = 1 / editor.XamlRoot.RasterizationScale;
            CheckPoint(node.TransformToVisual(editor).TransformPoint(default), 61, 34, "Inset node in editor space", pixel);
            CheckPoint(editor.GetLocationInsideEditor(new Point(61, 34), editor), 37, 22, "Inset node in graph space", pixel);

            var calls = new List<string>();
            ViewportUpdatedEventArgs? original = null;
            editor.ViewportUpdated += (_, args) =>
            {
                calls.Add("editor");
                original = args;
                args.Handled = true;
            };
            NodifyEditor.AddViewportUpdatedHandler(border, (_, _) => calls.Add("ordinary"));
            NodifyEditor.AddViewportUpdatedHandler(border, (sender, args) =>
            {
                Require(ReferenceEquals(args, original) && ReferenceEquals(sender, border) && ReferenceEquals(args.Source, editor),
                    "ViewportUpdated did not preserve the source and handled event on its route.");
                calls.Add("border");
            }, handledEventsToo: true);
            editor.ViewportLocation = new Point(-12, -6);
            Require(calls.SequenceEqual(new[] { "editor", "border" }), "Unexpected ViewportUpdated route: " + string.Join(", ", calls));
            CheckPoint(editor.GetLocationInsideEditor(new Point(73, 40), editor), 37, 22, "Inset presenter after pan", pixel);
            Console.WriteLine("PASS inset items presenter coordinates and handled viewport event route");
        }
        finally
        {
            Host.Children.Remove(border);
        }
    }
}

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Nodify;
using Windows.Foundation;
using ItemContainer = Nodify.ItemContainer;

namespace ContractClient;

public sealed partial class ContractView
{
    private async Task VerifyScrollBindingsAsync()
    {
        var model = new NodeViewModel();
        var editor = new NodifyEditor
        {
            Width = 200,
            Height = 120,
            HorizontalScrollBarVisibility = Visibility.Visible
        };
        editor.Items.Add(new ItemContainer { Width = 24, Height = 24, Location = new Point(-80, -40) });
        editor.Items.Add(new ItemContainer { Width = 24, Height = 24, Location = new Point(400, 280) });
        editor.SetBinding(NodifyEditor.ViewportLocationProperty, new Binding
        {
            Source = model,
            Path = new PropertyPath(nameof(NodeViewModel.Location)),
            Mode = BindingMode.TwoWay
        });
        Host.Children.Add(editor);
        try
        {
            await WaitForAsync(() => editor.ItemsExtent.Width >= 500, "scroll binding scene layout");
            model.Location = new Point(10, 20);
            var oldBar = FindBar(editor, "PART_HorizontalScrollBar");
            Require(oldBar.Value == 90, "Bound viewport did not update the scroll thumb.");
            oldBar.Value = 120;
            Require(model.Location == new Point(40, 20), "Scroll thumb did not update the bound viewport.");

            editor.Template = (ControlTemplate)Resources["InsetViewportTemplate"];
            ApplySceneTemplate("inset template without scroll bars");
            editor.ClearValue(Control.TemplateProperty);
            ApplySceneTemplate("default template with scroll bars");
            var newBar = FindBar(editor, "PART_HorizontalScrollBar");
            Require(!ReferenceEquals(oldBar, newBar), "Retemplating did not create a new scroll thumb.");
            oldBar.Value = 100;
            Require(model.Location == new Point(40, 20), "Detached scroll thumb moved the viewport.");
            model.Location = new Point(-30, 0);
            await WaitForAsync(() => newBar.Value == 50, "restored scroll bar and binding after retemplating");
            newBar.Value = 60;
            Require(model.Location == new Point(-20, 0), "New scroll thumb did not update the model.");
            editor.SetHorizontalOffset(double.NaN);
            Require(double.IsNaN(editor.HorizontalOffset) && double.IsNaN(editor.ViewportLocation.X) && editor.ViewportLocation.Y == 0,
                "NaN offset did not propagate along its axis.");
            editor.SetHorizontalOffset(30);
            CheckPoint(editor.ViewportLocation, -50, 0, "Finite offset after NaN");
            editor.SetHorizontalOffset(double.PositiveInfinity);
            CheckPoint(editor.ViewportLocation, -80, 0, "Infinite offset resets to the scroll origin");
            Console.WriteLine("PASS scroll bar and bound viewport remain synchronized after retemplating");
        }
        finally
        {
            Host.Children.Remove(editor);
        }

        void ApplySceneTemplate(string description)
        {
            try
            {
                editor.ApplyTemplate();
                editor.UpdateLayout();
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Could not apply {description} to the populated editor.", ex);
            }
        }
    }
}

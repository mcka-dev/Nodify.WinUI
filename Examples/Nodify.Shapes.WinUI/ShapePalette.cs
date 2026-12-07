using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;
using Nodify.Shapes.Canvas;

namespace Nodify.Shapes.WinUI;

public sealed partial class ShapePalette : StackPanel
{
    public ShapePalette()
    {
        Orientation = Orientation.Horizontal;
        Spacing = 2;
        foreach (var color in ShapeViewModel.Colors)
        {
            var button = new Button
            {
                Padding = new Thickness(3),
                Content = new Border
                {
                    Width = 16,
                    Height = 16,
                    CornerRadius = new CornerRadius(3),
                    Background = new SolidColorBrush(color)
                },
                CommandParameter = color
            };
            AutomationProperties.SetName(button, $"#{color.R:X2}{color.G:X2}{color.B:X2}");
            button.SetBinding(Button.CommandProperty, new Binding
            {
                Path = new PropertyPath(nameof(ShapeToolbarViewModel.SetColorCommand))
            });
            Children.Add(button);
        }
    }
}

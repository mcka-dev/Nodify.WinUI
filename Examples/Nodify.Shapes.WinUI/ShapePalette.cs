using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;
using Nodify.Shapes.Canvas;
using Windows.UI;

namespace Nodify.Shapes.WinUI;

public sealed partial class ShapePalette : StackPanel
{
    public static readonly DependencyProperty SelectedColorProperty = DependencyProperty.Register(
        nameof(SelectedColor), typeof(Color), typeof(ShapePalette),
        new PropertyMetadata(default(Color), (sender, _) => ((ShapePalette)sender).RefreshSelection()));

    public Color SelectedColor
    {
        get => (Color)GetValue(SelectedColorProperty);
        set => SetValue(SelectedColorProperty, value);
    }

    public ShapePalette()
    {
        InitializeComponent();
        SizeChanged += (_, args) =>
        {
            if (DataContext is ShapeToolbarViewModel toolbar)
                toolbar.UpdateHeight(args.NewSize.Height);
        };
        DataContextChanged += (_, args) =>
        {
            if (args.NewValue is ShapeToolbarViewModel toolbar)
                toolbar.UpdateHeight(ActualHeight);
        };
        var style = (Style)Resources["SwatchButton"];
        foreach (var color in ShapeViewModel.Colors)
        {
            var button = new Button
            {
                Style = style,
                Background = new SolidColorBrush(color),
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

    private void RefreshSelection()
    {
        var brush = (Brush)Resources["SelectedSwatchBrush"];
        var selected = SelectedColor;
        foreach (Button button in Children)
            button.BorderBrush = button.CommandParameter is Color color && color == selected ? brush : null;
    }
}

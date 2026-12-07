using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;

namespace Nodify;

public partial class ItemContainer
{
    public static readonly DependencyProperty HighlightBrushProperty = DependencyProperty.Register(
        nameof(HighlightBrush), typeof(Brush), typeof(ItemContainer), new PropertyMetadata(null));
    public static readonly DependencyProperty SelectedBrushProperty = DependencyProperty.Register(
        nameof(SelectedBrush), typeof(Brush), typeof(ItemContainer), new PropertyMetadata(null));
    public static readonly DependencyProperty SelectedBorderThicknessProperty = DependencyProperty.Register(
        nameof(SelectedBorderThickness), typeof(Thickness), typeof(ItemContainer), new PropertyMetadata(new Thickness(2)));

    public Brush? HighlightBrush
    {
        get => (Brush?)GetValue(HighlightBrushProperty);
        set => SetValue(HighlightBrushProperty, value);
    }

    public Brush? SelectedBrush
    {
        get => (Brush?)GetValue(SelectedBrushProperty);
        set => SetValue(SelectedBrushProperty, value);
    }

    public Thickness SelectedBorderThickness
    {
        get => (Thickness)GetValue(SelectedBorderThicknessProperty);
        set => SetValue(SelectedBorderThicknessProperty, value);
    }

    public Thickness SelectedMargin => new(
        BorderThickness.Left - SelectedBorderThickness.Left,
        BorderThickness.Top - SelectedBorderThickness.Top,
        BorderThickness.Right - SelectedBorderThickness.Right,
        BorderThickness.Bottom - SelectedBorderThickness.Bottom);
}

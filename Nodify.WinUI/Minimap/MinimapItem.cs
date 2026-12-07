using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;

namespace Nodify;

/// <summary>Represents a graph item at its graph coordinates on the minimap.</summary>
public partial class MinimapItem : ContentControl
{
    public static readonly DependencyProperty LocationProperty = DependencyProperty.Register(
        nameof(Location), typeof(Point), typeof(MinimapItem), new PropertyMetadata(default(Point), OnLocationChanged));

    private BindingExpression? _generatedLocationBinding;

    public MinimapItem() => DefaultStyleKey = typeof(MinimapItem);

    public Point Location
    {
        get => GetValue(LocationProperty) is Point point ? point : default;
        set => SetValue(LocationProperty, value);
    }

    private static void OnLocationChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        if (VisualTreeHelper.GetParent(sender) is Panel panel)
            panel.InvalidateMeasure();
    }

    internal void UpdateGeneratedLocationBinding(object? item, string? memberPath)
    {
        if (_generatedLocationBinding != null && Equals(GetBindingExpression(LocationProperty), _generatedLocationBinding))
            ClearValue(LocationProperty);
        _generatedLocationBinding = null;
        if (item == null || string.IsNullOrWhiteSpace(memberPath) ||
            ReadLocalValue(LocationProperty) != DependencyProperty.UnsetValue)
            return;

        SetBinding(LocationProperty, new Binding
        {
            Source = item,
            Path = new PropertyPath(memberPath),
            Mode = BindingMode.TwoWay,
            FallbackValue = default(Point),
            TargetNullValue = default(Point)
        });
        _generatedLocationBinding = GetBindingExpression(LocationProperty);
    }
}

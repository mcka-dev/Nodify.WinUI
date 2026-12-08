using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Nodify.Shapes.Canvas;

namespace Nodify.Shapes.WinUI;

public sealed partial class ShapeSurface : UserControl
{
    public static readonly DependencyProperty ShapeProperty = DependencyProperty.Register(
        nameof(Shape), typeof(ShapeViewModel), typeof(ShapeSurface),
        new PropertyMetadata(null, static (sender, _) => ((ShapeSurface)sender).UpdateTemplate()));

    public ShapeSurface() => InitializeComponent();

    public ShapeViewModel? Shape
    {
        get => (ShapeViewModel?)GetValue(ShapeProperty);
        set => SetValue(ShapeProperty, value);
    }

    private void UpdateTemplate()
    {
        // The presenter can select a fallback before the compiled content binding first supplies the shape.
        ShapeVisual.ContentTemplate = Shape switch
        {
            EllipseViewModel => (DataTemplate)Resources["Ellipse"],
            TriangleViewModel => (DataTemplate)Resources["Triangle"],
            null => null,
            _ => (DataTemplate)Resources["Rectangle"]
        };
    }
}

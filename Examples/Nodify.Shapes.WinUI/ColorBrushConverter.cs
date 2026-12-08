using System.Globalization;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace Nodify.Shapes.WinUI;

public sealed class ColorBrushConverter : IValueConverter
{
    public object? Convert(object value, Type targetType, object parameter, string language)
    {
        if (value is not Color color)
            return null;

        var brush = new SolidColorBrush(color);
        if (parameter is string text && double.TryParse(text, CultureInfo.InvariantCulture, out double opacity))
            brush.Opacity = opacity;

        return brush;
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language) => throw new NotSupportedException();
}

using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace Nodify.Shapes.WinUI;

public sealed class ColorBrushConverter : IValueConverter
{
    public object? Convert(object value, Type targetType, object parameter, string language) =>
        value is Color color ? new SolidColorBrush(color) : null;

    public object ConvertBack(object value, Type targetType, object parameter, string language) => throw new NotSupportedException();
}

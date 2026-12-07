using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;

namespace Nodify.Playground.WinUI;

public sealed class SettingFilterConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language) =>
        value is string filter && parameter is string label &&
        !label.Contains(filter.Trim(), StringComparison.OrdinalIgnoreCase)
            ? Visibility.Collapsed
            : Visibility.Visible;

    public object ConvertBack(object value, Type targetType, object parameter, string language) => throw new NotSupportedException();
}

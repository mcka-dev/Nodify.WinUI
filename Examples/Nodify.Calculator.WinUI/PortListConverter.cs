using System.Collections;
using Microsoft.UI.Xaml.Data;

namespace Nodify.Calculator.WinUI;

public sealed class PortListConverter : IValueConverter
{
    public object? Convert(object value, Type targetType, object parameter, string language) => value switch
    {
        ConnectorViewModel port => new[] { port },
        IEnumerable ports => ports,
        _ => null
    };

    public object ConvertBack(object value, Type targetType, object parameter, string language) =>
        throw new NotSupportedException();
}

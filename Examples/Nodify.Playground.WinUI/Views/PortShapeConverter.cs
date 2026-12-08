using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;

namespace Nodify.Playground.WinUI;

public sealed class PortShapeConverter : IValueConverter
{
    public DependencyObject? Circle { get; set; }
    public DependencyObject? Square { get; set; }
    public DependencyObject? Triangle { get; set; }

    public object? Convert(object value, Type targetType, object parameter, string language) => value switch
    {
        ConnectorShape.Square => Square,
        ConnectorShape.Triangle => Triangle,
        _ => Circle
    };

    public object ConvertBack(object value, Type targetType, object parameter, string language) => throw new NotSupportedException();
}

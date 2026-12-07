using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;

namespace Nodify.Playground.WinUI;

public sealed class PortShapeConverter : IValueConverter
{
    public ControlTemplate? Circle { get; set; }
    public ControlTemplate? Square { get; set; }
    public ControlTemplate? Triangle { get; set; }

    public object? Convert(object value, Type targetType, object parameter, string language) => value switch
    {
        ConnectorShape.Square => Square,
        ConnectorShape.Triangle => Triangle,
        _ => Circle
    };

    public object ConvertBack(object value, Type targetType, object parameter, string language) => throw new NotSupportedException();
}

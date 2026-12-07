using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;

namespace Nodify.StateMachine.WinUI;

public sealed class PathBrushConverter : IValueConverter
{
    public Brush? ActiveBrush { get; set; }
    public Brush? IdleBrush { get; set; }

    public object? Convert(object value, Type targetType, object parameter, string language) =>
        value is true ? ActiveBrush : IdleBrush;

    public object ConvertBack(object value, Type targetType, object parameter, string language) => throw new NotSupportedException();
}

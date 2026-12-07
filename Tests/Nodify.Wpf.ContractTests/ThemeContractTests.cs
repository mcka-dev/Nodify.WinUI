using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Xunit;

namespace Nodify.Wpf.ContractTests;

public sealed class ThemeContractTests
{
    [Theory]
    [InlineData("Light", "#FFFFFFFF", "#FF5C6A98")]
    [InlineData("Dark", "#FF1E1E1E", "#FF1E1E1E")]
    [InlineData("Nodify", "#FF332155", "#FF451E63")]
    public Task PalettesStyleTheEditorAndNodes(string theme, string background, string header) => StaThread.Run(() =>
    {
        var host = new Grid();
        host.Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri($"pack://application:,,,/Nodify;component/Themes/{theme}.xaml", UriKind.Absolute)
        });
        var editor = new NodifyEditor();
        var node = new Node { Header = "Palette" };
        host.Children.Add(editor);
        host.Children.Add(node);
        host.Measure(new Size(400, 240));
        host.Arrange(new Rect(0, 0, 400, 240));

        Assert.Equal(background, Assert.IsType<SolidColorBrush>(editor.Background).Color.ToString());
        Assert.Equal(header, Assert.IsType<SolidColorBrush>(node.HeaderBrush).Color.ToString());
        Assert.IsType<Style>(host.FindResource("Minimap.ViewportStyle"));

        var overrideBrush = new SolidColorBrush(Colors.Teal);
        node.Resources["Node.HeaderBrush"] = overrideBrush;
        node.SetResourceReference(Node.HeaderBrushProperty, "Node.HeaderBrush");
        Assert.Equal(overrideBrush.Color, Assert.IsType<SolidColorBrush>(node.HeaderBrush).Color);
    });
}

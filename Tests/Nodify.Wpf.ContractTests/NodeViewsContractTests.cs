using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using Xunit;

namespace Nodify.Wpf.ContractTests;

public sealed class NodeViewsContractTests
{
    [Fact]
    public Task HeaderFooterAndGroupStylesFollowContentAndTemplateChanges() => StaThread.Run(() =>
    {
        var firstInputStyle = new GroupStyle();
        var secondInputStyle = new GroupStyle();
        var outputStyle = new GroupStyle();
        var groupedView = CollectionViewSource.GetDefaultView(new ObservableCollection<string> { "One", "Two" });
        groupedView.GroupDescriptions.Add(new PropertyGroupDescription(nameof(string.Length)));
        var node = new Node { Header = "Header", Content = "Body", Footer = "Footer", Input = groupedView };
        node.InputGroupStyle.Add(firstInputStyle);
        node.OutputGroupStyle.Add(outputStyle);
        Layout(node);

        Assert.True(node.HasHeader);
        Assert.True(node.HasFooter);
        Assert.Equal(new Thickness(16, 0, 16, 0), node.ContentPadding);
        var input = Assert.IsType<ItemsControl>(node.Template.FindName("PART_Input", node));
        var output = Assert.IsType<ItemsControl>(node.Template.FindName("PART_Output", node));
        Assert.Collection(input.GroupStyle, value => Assert.Same(firstInputStyle, value));
        Assert.Collection(output.GroupStyle, value => Assert.Same(outputStyle, value));
        Assert.True(input.IsGrouping);

        node.InputGroupStyle.Add(secondInputStyle);
        node.InputGroupStyle.Move(1, 0);
        Assert.Equal(new[] { secondInputStyle, firstInputStyle }, input.GroupStyle);
        node.InputGroupStyle.Remove(secondInputStyle);
        Assert.Collection(input.GroupStyle, value => Assert.Same(firstInputStyle, value));
        node.InputGroupStyle.Clear();
        Assert.Empty(input.GroupStyle);
        node.InputGroupStyle.Add(firstInputStyle);
        node.Header = null;
        node.ClearValue(Node.FooterProperty);
        Assert.False(node.HasHeader);
        Assert.False(node.HasFooter);

        node.Template = (ControlTemplate)XamlReader.Parse("""
            <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                             xmlns:nodify="clr-namespace:Nodify;assembly=Nodify"
                             TargetType="nodify:Node">
                <StackPanel>
                    <ItemsControl x:Name="PART_Input" />
                    <ItemsControl x:Name="PART_Output" />
                </StackPanel>
            </ControlTemplate>
            """);
        Layout(node);
        Assert.Collection(Assert.IsType<ItemsControl>(node.Template.FindName("PART_Input", node)).GroupStyle,
            value => Assert.Same(firstInputStyle, value));
        Assert.Collection(Assert.IsType<ItemsControl>(node.Template.FindName("PART_Output", node)).GroupStyle,
            value => Assert.Same(outputStyle, value));
    });

    [Theory]
    [InlineData(Orientation.Horizontal)]
    [InlineData(Orientation.Vertical)]
    public Task PortsArrangeTheirHeaderBeforeOrAfterTheCustomThumb(Orientation orientation) => StaThread.Run(() =>
    {
        var template = (ControlTemplate)XamlReader.Parse("""
            <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                             TargetType="Control">
                <Border Width="22" Height="18" />
            </ControlTemplate>
            """);
        var inputHeader = new Border { Width = 17, Height = 14 };
        var outputHeader = new Border { Width = 17, Height = 14 };
        var input = new NodeInput { Header = inputHeader, Orientation = orientation, ConnectorTemplate = template };
        var output = new NodeOutput { Header = outputHeader, Orientation = orientation, ConnectorTemplate = template };
        CheckPort(input, inputHeader, true);
        CheckPort(output, outputHeader, false);

        void CheckPort(Connector port, FrameworkElement header, bool isInput)
        {
            using var scene = Attach(port);
            Layout(port);
            Assert.NotNull(port.Template);
            var thumb = Assert.IsAssignableFrom<Control>(port.Template.FindName("PART_Connector", port));
            Assert.Same(template, thumb.Template);
            Assert.Equal(22, thumb.ActualWidth);
            var thumbLocation = thumb.TranslatePoint(default, port);
            var headerLocation = header.TranslatePoint(default, port);
            Assert.Equal(isInput, orientation == Orientation.Horizontal
                ? thumbLocation.X < headerLocation.X : thumbLocation.Y < headerLocation.Y);
        }
    });

    [Fact]
    public Task StateExcludesInteractiveContentAndKnotOffersAConnectorTemplate() => StaThread.Run(() =>
    {
        var trace = new List<string>();
        var content = new Border { Width = 30, Height = 30 };
        var state = new StateNodeInputProbe(content, trace);
        using var stateScene = Attach(state);
        Layout(state);
        Assert.NotNull(state.Template);
        var frame = Assert.IsType<Border>(state.Template.FindName("Border", state));
        RaiseClick(content);
        Assert.Empty(trace);
        RaiseClick(frame);
        Assert.Equal(["connector/MouseDown", "connector/MouseUp"], trace);

        var knot = new KnotNode { Content = "Model" };
        using var knotScene = Attach(knot);
        Layout(knot);
        Assert.IsType<Connector>(knot.ContentTemplate.LoadContent());
        var customTemplate = (DataTemplate)XamlReader.Parse("""
            <DataTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                          xmlns:nodify="clr-namespace:Nodify;assembly=Nodify">
                <nodify:Connector Width="22" Height="18" />
            </DataTemplate>
            """);
        knot.ContentTemplate = customTemplate;
        Layout(knot);
        var connector = EnumerateVisuals(knot).OfType<Connector>().Single();
        Assert.Equal(22, connector.ActualWidth);
        Assert.Equal("Model", connector.DataContext);
    });

    private static void Layout(FrameworkElement element)
    {
        element.Measure(new Size(400, 200));
        element.Arrange(new Rect(new Point(), element.DesiredSize));
        element.UpdateLayout();
    }

    private static HwndSource Attach(FrameworkElement element)
    {
        var source = new HwndSource(new HwndSourceParameters("Nodify node views contract")
        {
            Width = 400,
            Height = 200
        });
        element.Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri("pack://application:,,,/Nodify;component/Themes/Styles/Controls.xaml")
        });
        source.RootVisual = element;
        element.Dispatcher.Invoke(() => { }, DispatcherPriority.Loaded);
        return source;
    }

    private static void RaiseClick(UIElement element)
    {
        element.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left)
        {
            RoutedEvent = Mouse.MouseDownEvent
        });
        element.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left)
        {
            RoutedEvent = Mouse.MouseUpEvent
        });
    }

    private static IEnumerable<DependencyObject> EnumerateVisuals(DependencyObject root)
    {
        yield return root;
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
            foreach (var visual in EnumerateVisuals(VisualTreeHelper.GetChild(root, i)))
                yield return visual;
    }
}

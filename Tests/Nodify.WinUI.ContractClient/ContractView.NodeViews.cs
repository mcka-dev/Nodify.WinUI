using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Nodify;
using Windows.Foundation;

namespace ContractClient;

public sealed partial class ContractView
{
    private async Task VerifyNodeViewsAsync(Window window, bool nativeInput)
    {
        var node = new Node { Header = "Header", Content = "Body", Footer = "Footer" };
        var inputTemplate = (DataTemplate)ReadXaml("""
            <DataTemplate {0}>
                <nodify:NodeInput Header="{Binding}" />
            </DataTemplate>
            """);
        var outputTemplate = (DataTemplate)ReadXaml("""
            <DataTemplate {0}>
                <nodify:NodeOutput Header="{Binding}" />
            </DataTemplate>
            """);
        var connectorTemplate = (ControlTemplate)ReadXaml("""
            <ControlTemplate {0} TargetType="Control">
                <Border Width="22" Height="18" />
            </ControlTemplate>
            """);
        var headerStyle = new Style(typeof(Border));
        headerStyle.Setters.Add(new Setter(Border.PaddingProperty, new Thickness(8)));
        var footerStyle = new Style(typeof(Border));
        var contentStyle = new Style(typeof(Border));
        node.HeaderContainerStyle = headerStyle;
        node.FooterContainerStyle = footerStyle;
        node.ContentContainerStyle = contentStyle;
        node.ContentPadding = new Thickness(12, 4, 12, 4);
        node.InputConnectorTemplate = inputTemplate;
        node.OutputConnectorTemplate = outputTemplate;
        node.Input = new ObservableCollection<string> { "Input" };
        node.Output = new ObservableCollection<string> { "Output" };
        var inputStyle = new GroupStyle();
        var outputStyle = new GroupStyle();
        node.InputGroupStyle.Add(inputStyle);
        node.OutputGroupStyle.Add(outputStyle);

        var stop = new Button { Content = "Content" };
        var state = (ProbeStateNode)((DataTemplate)Resources["StateNodeProbeTemplate"]).LoadContent();
        state.Content = stop;
        var knot = new KnotNode();
        var customKnot = new KnotNode
        {
            Content = "Custom knot",
            ContentTemplate = (DataTemplate)ReadXaml("""
                <DataTemplate {0}>
                    <nodify:Connector Width="22" Height="18" />
                </DataTemplate>
                """)
        };
        var panel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 16,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            Children = { state, knot, customKnot, node }
        };
        Canvas.SetZIndex(panel, 1);
        Host.Children.Add(panel);
        try
        {
            await WaitForAsync(() => node.IsLoaded && node.ActualWidth > 0, "Node layout");
            var header = FindVisual<Border>(node, element => element.Name == "HeaderContainer");
            var body = FindVisual<Border>(node, element => element.Name == "ContentContainer");
            var footer = FindVisual<Border>(node, element => element.Name == "FooterContainer");
            Require(node.HasHeader && node.HasFooter && header.Style == headerStyle &&
                footer.Style == footerStyle && body.Style == contentStyle,
                "Node did not apply all three content container styles.");
            Require(header.Child is ContentPresenter { Content: "Header" } && footer.Child is ContentPresenter { Content: "Footer" } &&
                FindVisual<Border>(body, element => element.Padding == node.ContentPadding).Child is ContentPresenter { Content: "Body" },
                "Node did not pass content and padding through to its template.");
            node.Header = null;
            node.Footer = null;
            await WaitForAsync(() => header.Visibility == Visibility.Collapsed && footer.Visibility == Visibility.Collapsed,
                "Hide absent node header and footer");
            node.Header = "Updated Header";
            node.Footer = "Updated Footer";
            await WaitForAsync(() => node.HasHeader && node.HasFooter && header.Visibility == Visibility.Visible &&
                footer.Visibility == Visibility.Visible, "Show new header and footer");

            var input = FindVisual<ItemsControl>(node, element => element.Name == "PART_Input");
            var output = FindVisual<ItemsControl>(node, element => element.Name == "PART_Output");
            Require(input.GroupStyle.SequenceEqual(new[] { inputStyle }) && output.GroupStyle.SequenceEqual(new[] { outputStyle }),
                "Node did not apply group styles created before template application.");
            var addedStyle = new GroupStyle();
            var replacedStyle = new GroupStyle();
            node.InputGroupStyle.Insert(0, addedStyle);
            node.InputGroupStyle.Move(1, 0);
            node.InputGroupStyle[1] = replacedStyle;
            Require(input.GroupStyle.SequenceEqual(new[] { inputStyle, replacedStyle }) &&
                output.GroupStyle.SequenceEqual(new[] { outputStyle }),
                "Node did not synchronize group-style insertion, movement and replacement.");
            node.InputGroupStyle.Remove(inputStyle);
            Require(input.GroupStyle.SequenceEqual(new[] { replacedStyle }), "Node did not remove a group style.");
            node.InputGroupStyle.Clear();
            Require(input.GroupStyle.Count == 0, "Node did not reset the input group styles.");
            node.InputGroupStyle.Add(inputStyle);

            node.UpdateLayout();
            var inPort = FindVisual<NodeInput>(input, element => Equals(element.Header, "Input"));
            var outPort = FindVisual<NodeOutput>(output, element => Equals(element.Header, "Output"));
            inPort.ConnectorTemplate = connectorTemplate;
            outPort.ConnectorTemplate = connectorTemplate;
            await VerifyPortLayoutAsync(Orientation.Horizontal);
            await VerifyPortLayoutAsync(Orientation.Vertical);

            var groups = new CollectionViewSource
            {
                IsSourceGrouped = true,
                Source = new ObservableCollection<ObservableCollection<string>> { new() { "Grouped input" } }
            };
            node.Input = groups.View;
            await WaitForAsync(() => input.IsGrouping, "Apply a grouped WinUI list to the node");
            node.UpdateLayout();
            var groupedPort = FindVisual<NodeInput>(input, element => Equals(element.Header, "Grouped input"));
            await WaitForAsync(() => groupedPort.IsLoaded && groupedPort.ActualWidth > 0, "Lay out the grouped port");
            node.Template = (ControlTemplate)ReadXaml("""
                <ControlTemplate {0} TargetType="nodify:Node">
                    <StackPanel>
                        <ItemsControl x:Name="PART_Input" />
                        <ItemsControl x:Name="PART_Output" />
                    </StackPanel>
                </ControlTemplate>
                """);
            node.ApplyTemplate();
            Require(FindVisual<ItemsControl>(node, element => element.Name == "PART_Input").GroupStyle.SequenceEqual(new[] { inputStyle }) &&
                FindVisual<ItemsControl>(node, element => element.Name == "PART_Output").GroupStyle.SequenceEqual(new[] { outputStyle }),
                "Node did not transfer current styles to the replacement template parts.");
            Console.WriteLine("PASS node content, both port orientations and custom templates, grouped inputs and template replacement");

            var frame = FindVisual<Border>(state, element => element.Name == "PART_Connector");
            var content = FindVisual<Border>(state, element => element.Name == "PART_Content");
            Require(state.Accepts(frame) && !state.Accepts(content) && !state.Accepts(stop),
                "StateNode did not exclude PART_Content and its children from connector gestures.");
            var defaultConnector = FindVisual<Connector>(knot, _ => true);
            var customConnector = FindVisual<Connector>(customKnot, element => element.Width == 22);
            Require(defaultConnector.IsLoaded && customConnector.DataContext is "Custom knot",
                "KnotNode did not load the default connector and preserve the custom connector's data context.");
            Console.WriteLine("PASS state node content filter and default/custom knot connector templates");

            if (nativeInput)
            {
                panel.UpdateLayout();
                int buttonClicks = 0;
                stop.Command = new RelayCommand(() => buttonClicks++);
                Require(stop.Focus(FocusState.Programmatic), "The content button could not receive focus.");
                var pointerTrace = new List<string>();
                TracePointer(stop, "button");
                TracePointer(state, "state");
                TracePointer(panel, "panel");
                await ClickNodePartAsync("StateNode content button", stop,
                    new Point(stop.ActualWidth / 2, stop.ActualHeight / 2), () => buttonClicks == 1,
                    () => string.Join(", ", pointerTrace));
                Require(state.Presses == 0 && state.Releases == 0, "StateNode forwarded interactive content to the connector processor.");
                await ClickNodePartAsync("StateNode frame", frame, new Point(5, frame.ActualHeight / 2), () => state.Releases == 1);
                Require(state.Presses == 1, "The StateNode frame did not send the native press to the connector processor.");

                await VerifyKnotPointerAsync(defaultConnector, "default knot");
                await VerifyKnotPointerAsync(customConnector, "custom knot");
                Console.WriteLine("PASS native StateNode input filtering and default/custom KnotNode hit targets");

                void TracePointer(UIElement target, string name)
                {
                    target.AddHandler(PointerPressedEvent,
                        new PointerEventHandler((_, args) => pointerTrace.Add($"{name} press {args.OriginalSource.GetType().Name} ({args.Handled})")), true);
                    target.AddHandler(PointerReleasedEvent,
                        new PointerEventHandler((_, args) => pointerTrace.Add($"{name} release {args.OriginalSource.GetType().Name} ({args.Handled})")), true);
                }
            }

            async Task VerifyPortLayoutAsync(Orientation orientation)
            {
                inPort.Orientation = orientation;
                outPort.Orientation = orientation;
                panel.UpdateLayout();
                try
                {
                    await WaitForAsync(() => CheckPort(inPort, "Input", true).Matches && CheckPort(outPort, "Output", false).Matches,
                        $"Attach custom port templates and arrange {orientation} port headers");
                }
                catch (TimeoutException exception)
                {
                    throw new InvalidOperationException(
                        $"{orientation} layout: input {CheckPort(inPort, "Input", true)}, output {CheckPort(outPort, "Output", false)}.", exception);
                }

                (bool Matches, bool UsesTemplate, double Width, double ThumbOffset, double HeaderOffset) CheckPort(
                    Connector port, string label, bool isInput)
                {
                    var target = FindVisual<Control>(port, element => element.Name == "PART_Connector");
                    var presenter = FindVisual<ContentPresenter>(port, element => Equals(element.Content, label));
                    var targetLocation = target.TransformToVisual(port).TransformPoint(default);
                    var headerLocation = presenter.TransformToVisual(port).TransformPoint(default);
                    double targetOffset = orientation == Orientation.Horizontal ? targetLocation.X : targetLocation.Y;
                    double headerOffset = orientation == Orientation.Horizontal ? headerLocation.X : headerLocation.Y;
                    double physicalPixel = 1 / port.XamlRoot.RasterizationScale;
                    bool usesTemplate = target.Template == connectorTemplate;
                    bool matches = usesTemplate && Math.Abs(target.ActualWidth - 22) <= physicalPixel &&
                        (isInput ? targetOffset < headerOffset : targetOffset > headerOffset);
                    return (matches, usesTemplate, target.ActualWidth, targetOffset, headerOffset);
                }
            }

            async Task VerifyKnotPointerAsync(Connector connector, string name)
            {
                bool pressed = false;
                bool released = false;
                connector.AddHandler(PointerPressedEvent, new PointerEventHandler((_, _) => pressed = true), true);
                connector.AddHandler(PointerReleasedEvent, new PointerEventHandler((_, _) => released = true), true);
                await ClickNodePartAsync(name, connector, new Point(connector.ActualWidth / 2, connector.ActualHeight / 2), () => released);
                Require(pressed, "The visible knot connector did not receive the native press.");
            }

            async Task ClickNodePartAsync(string name, FrameworkElement element, Point point, Func<bool> released,
                Func<string>? describeEvents = null)
            {
                var hostPoint = element.TransformToVisual(window.Content).TransformPoint(point);
                var position = NativePointer.ToScreen(window, element, point);
                var hits = VisualTreeHelper.FindElementsInHostCoordinates(hostPoint, Host)
                    .OfType<FrameworkElement>()
                    .Select(hit => string.IsNullOrEmpty(hit.Name) ? hit.GetType().Name : hit.Name)
                    .ToArray();
                try
                {
                    await NativePointer.ClickAsync(window, position, false, false, released);
                }
                catch (TimeoutException exception)
                {
                    throw new InvalidOperationException(
                        $"{name} at {hostPoint} ({position}) hit [{string.Join(", ", hits)}]. " +
                        $"StateNode processed {state.Presses} presses and {state.Releases} releases. {describeEvents?.Invoke()}", exception);
                }
            }
        }
        finally
        {
            Host.Children.Remove(panel);
        }
    }

    private static object ReadXaml(string markup) => XamlReader.Load(markup.Replace("{0}", """
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:nodify="using:Nodify"
        """));
}

using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Markup;
using System.Windows.Media;
using Nodify.Interactivity;
using Xunit;

namespace Nodify.Wpf.ContractTests;

public sealed class DecoratorContractTests
{
    [Fact]
    public Task ShapesDecoratorsUseSeparateSourceTemplateStyleAndFitBounds() => StaThread.Run(() =>
    {
        var toolbarModel = new GraphNode { Location = new Point(12, 20) };
        var cursorModel = new GraphNode { Location = new Point(-18, -12) };
        var source = new ObservableCollection<object> { toolbarModel };
        var explicitDecorator = new DecoratorContainer { Location = new Point(140, 54), Width = 22, Height = 14 };
        var toolbarTemplate = CreateTemplate("""<Button x:Name="ShapeColorSwatch" Width="70" Height="24" Content="Change color" />""");
        var cursorTemplate = CreateTemplate("""<Path x:Name="RemoteCursor" Width="12" Height="14" IsHitTestVisible="False" Data="M0,0 L12,8 L7,9 L4,14 Z" Fill="SteelBlue" Stretch="Fill" />""");
        var selector = new DecoratorProbeTemplateSelector(toolbarModel, toolbarTemplate, cursorTemplate);
        explicitDecorator.Content = toolbarModel;
        explicitDecorator.ContentTemplateSelector = new DecoratorProbeTemplateSelector(toolbarModel, cursorTemplate, toolbarTemplate);
        var style = new Style(typeof(DecoratorContainer));
        style.Setters.Add(new Setter(DecoratorContainer.LocationProperty, new Binding(nameof(GraphNode.Location))));
        var editor = new NodifyEditor
        {
            Decorators = source,
            DecoratorTemplate = toolbarTemplate,
            DecoratorContainerStyle = style,
            DisableAutoPanning = true,
            MaxViewportZoom = 4
        };
        editor.Items.Add(new ItemContainer(editor) { Location = new Point(10, 20), Width = 48, Height = 28 });
        var size = new Size(300, 160);
        editor.Measure(size);
        editor.Arrange(new Rect(size));
        editor.UpdateLayout();
        var decorators = Find<DecoratorsControl>(editor);
        Assert.False(NodifyEditor.AutoRegisterDecoratorsLayer);
        Assert.Same(KeyboardNavigationLayerId.Decorators, decorators.Id);
        Assert.True(editor.RegisterNavigationLayer(decorators));
        Assert.True(editor.ActivateNavigationLayer(KeyboardNavigationLayerId.Decorators));
        Assert.Same(decorators, editor.ActiveNavigationLayer);
        Assert.Same(editor, decorators.Editor);
        var toolbar = (DecoratorContainer)decorators.ItemContainerGenerator.ContainerFromItem(toolbarModel);
        Assert.Same(decorators, toolbar.Owner);
        Assert.Equal(new Rect(12, 20, 70, 24), toolbar.Bounds);
        Assert.Equal("Change color", Find<Button>(toolbar).Content);

        editor.ClearValue(NodifyEditor.DecoratorTemplateProperty);
        editor.DecoratorTemplateSelector = selector;
        source.Add(cursorModel);
        source.Add(explicitDecorator);
        editor.UpdateLayout();
        toolbar = (DecoratorContainer)decorators.ItemContainerGenerator.ContainerFromItem(toolbarModel);
        Assert.Same(explicitDecorator, decorators.ItemContainerGenerator.ContainerFromItem(explicitDecorator));
        Assert.False(Find<System.Windows.Shapes.Path>((DecoratorContainer)decorators.ItemContainerGenerator.ContainerFromItem(cursorModel)).IsHitTestVisible);
        Assert.False(Find<System.Windows.Shapes.Path>(explicitDecorator).IsHitTestVisible);
        Assert.Equal(new Rect(-18, -12, 180, 80), editor.DecoratorsExtent);
        Assert.Equal(new Rect(10, 20, 48, 28), editor.ItemsExtent);

        var changes = new List<string>();
        toolbar.LocationChanged += (_, args) =>
        {
            Assert.Same(toolbar, args.OriginalSource);
            changes.Add("toolbar");
        };
        editor.AddHandler(DecoratorContainer.LocationChangedEvent, new RoutedEventHandler((_, args) =>
        {
            Assert.Same(toolbar, args.OriginalSource);
            changes.Add("editor");
            args.Handled = true;
        }));
        editor.AddHandler(DecoratorContainer.LocationChangedEvent, new RoutedEventHandler((_, _) => changes.Add("skipped")));
        editor.AddHandler(DecoratorContainer.LocationChangedEvent, new RoutedEventHandler((_, _) => changes.Add("observer")), true);
        toolbarModel.Location = new Point(16, 22);
        Assert.Equal(toolbarModel.Location, toolbar.Location);
        Assert.Equal(["toolbar", "editor", "observer"], changes);
        toolbar.Location = new Point(12, 20);
        Assert.Equal(toolbar.Location, toolbarModel.Location);

        explicitDecorator.Width = 32;
        editor.UpdateLayout();
        Assert.Equal(new Size(32, 14), explicitDecorator.ActualSize);
        Assert.Equal(new Rect(-18, -12, 190, 80), editor.DecoratorsExtent);
        editor.ViewportZoom = 2;
        editor.ViewportLocation = new Point(-24, -16);
        editor.UpdateLayout();
        var transform = toolbar.TransformToAncestor(editor);
        Assert.Equal(new Point(72, 72), transform.Transform(new Point()));
        Assert.Equal(new Point(142, 96), transform.Transform(new Point(70, 24)));

        editor.FitToScreen(editor.DecoratorsExtent);
        AssertCenter(77, 28);
        editor.FitToScreen();
        AssertCenter(34, 34);
        source.Clear();
        editor.UpdateLayout();
        Assert.Equal(default, editor.DecoratorsExtent);
        Assert.Equal(new Rect(10, 20, 48, 28), editor.ItemsExtent);

        void AssertCenter(double x, double y)
        {
            Point center = editor.GetLocationInsideEditor(new Point(150, 80), editor);
            Assert.Equal(x, center.X, 8);
            Assert.Equal(y, center.Y, 8);
        }
    });

    private static DataTemplate CreateTemplate(string content) => (DataTemplate)XamlReader.Parse($"""
        <DataTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                      xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
            {content}
        </DataTemplate>
        """);

    private static T Find<T>(DependencyObject root) where T : DependencyObject
    {
        var stack = new Stack<DependencyObject>();
        stack.Push(root);
        while (stack.TryPop(out var element))
        {
            if (element is T result)
                return result;
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(element); i++)
                stack.Push(VisualTreeHelper.GetChild(element, i));
        }
        throw new InvalidOperationException($"Missing {typeof(T).Name}.");
    }
}

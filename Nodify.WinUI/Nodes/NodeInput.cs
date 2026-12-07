using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;

namespace Nodify;

/// <summary>Displays a node's input connector and its header.</summary>
public partial class NodeInput : Connector
{
    public static readonly DependencyProperty HeaderProperty = DependencyProperty.Register(
        nameof(Header), typeof(object), typeof(NodeInput), new PropertyMetadata(null));
    public static readonly DependencyProperty HeaderTemplateProperty = DependencyProperty.Register(
        nameof(HeaderTemplate), typeof(DataTemplate), typeof(NodeInput), new PropertyMetadata(null));
    public static readonly DependencyProperty ConnectorTemplateProperty = DependencyProperty.Register(
        nameof(ConnectorTemplate), typeof(ControlTemplate), typeof(NodeInput), new PropertyMetadata(null));
    public static readonly DependencyProperty OrientationProperty = DependencyProperty.Register(
        nameof(Orientation), typeof(Orientation), typeof(NodeInput), new PropertyMetadata(Orientation.Horizontal,
            (sender, _) => ((NodeInput)sender).UpdateOrientationVisual()));

    public NodeInput()
    {
        DefaultStyleKey = typeof(NodeInput);
    }

    public object? Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    public DataTemplate? HeaderTemplate
    {
        get => (DataTemplate?)GetValue(HeaderTemplateProperty);
        set => SetValue(HeaderTemplateProperty, value);
    }

    public ControlTemplate? ConnectorTemplate
    {
        get => (ControlTemplate?)GetValue(ConnectorTemplateProperty);
        set => SetValue(ConnectorTemplateProperty, value);
    }

    public Orientation Orientation
    {
        get => (Orientation)GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        UpdateOrientationVisual();
    }

    private void UpdateOrientationVisual() =>
        VisualStateManager.GoToState(this, Orientation == Orientation.Vertical ? "Vertical" : "Horizontal", false);

    protected override void OnPointerEntered(PointerRoutedEventArgs args)
    {
        base.OnPointerEntered(args);
        VisualStateManager.GoToState(this, "PointerOver", false);
    }

    protected override void OnPointerExited(PointerRoutedEventArgs args)
    {
        base.OnPointerExited(args);
        VisualStateManager.GoToState(this, "Normal", false);
    }
}

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;

namespace Nodify;

/// <summary>A connector with an interactive content area.</summary>
[TemplatePart(Name = ElementContent, Type = typeof(UIElement))]
public partial class StateNode : Connector
{
    protected const string ElementContent = "PART_Content";

    public static readonly DependencyProperty HighlightBrushProperty = DependencyProperty.Register(
        nameof(HighlightBrush), typeof(Brush), typeof(StateNode), new PropertyMetadata(null));
    public static readonly DependencyProperty ContentProperty = DependencyProperty.Register(
        nameof(Content), typeof(object), typeof(StateNode), new PropertyMetadata(null));
    public static readonly DependencyProperty ContentTemplateProperty = DependencyProperty.Register(
        nameof(ContentTemplate), typeof(DataTemplate), typeof(StateNode), new PropertyMetadata(null));

    public StateNode()
    {
        DefaultStyleKey = typeof(StateNode);
    }

    public Brush? HighlightBrush
    {
        get => (Brush?)GetValue(HighlightBrushProperty);
        set => SetValue(HighlightBrushProperty, value);
    }

    public object? Content
    {
        get => GetValue(ContentProperty);
        set => SetValue(ContentProperty, value);
    }

    public DataTemplate? ContentTemplate
    {
        get => (DataTemplate?)GetValue(ContentTemplateProperty);
        set => SetValue(ContentTemplateProperty, value);
    }

    protected UIElement? ContentControl { get; private set; }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        ContentControl = GetTemplateChild(ElementContent) as UIElement;
    }

    protected override bool IsPointerGestureSource(object originalSource)
    {
        if (originalSource is not UIElement source)
            return false;

        for (DependencyObject? element = source; element is not null; element = VisualTreeHelper.GetParent(element))
        {
            if (ReferenceEquals(element, ContentControl))
                return false;
            if (ReferenceEquals(element, this))
                break;
        }

        return base.IsPointerGestureSource(originalSource);
    }

    protected override void OnPointerEntered(PointerRoutedEventArgs args)
    {
        base.OnPointerEntered(args);
        UpdateHighlight(args.OriginalSource);
    }

    protected override void OnPointerMoved(PointerRoutedEventArgs args)
    {
        base.OnPointerMoved(args);
        UpdateHighlight(args.OriginalSource);
    }

    protected override void OnPointerExited(PointerRoutedEventArgs args)
    {
        base.OnPointerExited(args);
        VisualStateManager.GoToState(this, "Normal", false);
    }

    private void UpdateHighlight(object originalSource) =>
        VisualStateManager.GoToState(this, IsPointerGestureSource(originalSource) ? "PointerOver" : "Normal", false);
}

using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace Nodify;

/// <summary>Displays node content and its input and output connectors.</summary>
[TemplatePart(Name = ElementInputItemsControl, Type = typeof(ItemsControl))]
[TemplatePart(Name = ElementOutputItemsControl, Type = typeof(ItemsControl))]
public partial class Node : ContentControl
{
    protected const string ElementInputItemsControl = "PART_Input";
    protected const string ElementOutputItemsControl = "PART_Output";

    public static readonly DependencyProperty HeaderProperty = DependencyProperty.Register(
        nameof(Header), typeof(object), typeof(Node), new PropertyMetadata(null, OnHeaderChanged));
    public static readonly DependencyProperty HeaderTemplateProperty = DependencyProperty.Register(
        nameof(HeaderTemplate), typeof(DataTemplate), typeof(Node), new PropertyMetadata(null));
    public static readonly DependencyProperty HeaderTemplateSelectorProperty = DependencyProperty.Register(
        nameof(HeaderTemplateSelector), typeof(DataTemplateSelector), typeof(Node), new PropertyMetadata(null));
    public static readonly DependencyProperty ContentBrushProperty = DependencyProperty.Register(
        nameof(ContentBrush), typeof(Brush), typeof(Node), new PropertyMetadata(null));
    public static readonly DependencyProperty HeaderBrushProperty = DependencyProperty.Register(
        nameof(HeaderBrush), typeof(Brush), typeof(Node), new PropertyMetadata(null));
    public static readonly DependencyProperty FooterBrushProperty = DependencyProperty.Register(
        nameof(FooterBrush), typeof(Brush), typeof(Node), new PropertyMetadata(null));
    public static readonly DependencyProperty FooterProperty = DependencyProperty.Register(
        nameof(Footer), typeof(object), typeof(Node), new PropertyMetadata(null, OnFooterChanged));
    public static readonly DependencyProperty FooterTemplateProperty = DependencyProperty.Register(
        nameof(FooterTemplate), typeof(DataTemplate), typeof(Node), new PropertyMetadata(null));
    public static readonly DependencyProperty InputConnectorTemplateProperty = DependencyProperty.Register(
        nameof(InputConnectorTemplate), typeof(DataTemplate), typeof(Node), new PropertyMetadata(null));
    public static readonly DependencyProperty OutputConnectorTemplateProperty = DependencyProperty.Register(
        nameof(OutputConnectorTemplate), typeof(DataTemplate), typeof(Node), new PropertyMetadata(null));
    public static readonly DependencyProperty InputProperty = DependencyProperty.Register(
        nameof(Input), typeof(object), typeof(Node), new PropertyMetadata(null));
    public static readonly DependencyProperty OutputProperty = DependencyProperty.Register(
        nameof(Output), typeof(object), typeof(Node), new PropertyMetadata(null));
    public static readonly DependencyProperty ContentContainerStyleProperty = DependencyProperty.Register(
        nameof(ContentContainerStyle), typeof(Style), typeof(Node), new PropertyMetadata(null));
    public static readonly DependencyProperty HeaderContainerStyleProperty = DependencyProperty.Register(
        nameof(HeaderContainerStyle), typeof(Style), typeof(Node), new PropertyMetadata(null));
    public static readonly DependencyProperty FooterContainerStyleProperty = DependencyProperty.Register(
        nameof(FooterContainerStyle), typeof(Style), typeof(Node), new PropertyMetadata(null));
    public static readonly DependencyProperty ContentPaddingProperty = DependencyProperty.Register(
        nameof(ContentPadding), typeof(Thickness), typeof(Node), new PropertyMetadata(new Thickness(16, 0, 16, 0)));
    public static readonly DependencyProperty HasHeaderProperty = DependencyProperty.Register(
        nameof(HasHeader), typeof(bool), typeof(Node), new PropertyMetadata(false));
    public static readonly DependencyProperty HasFooterProperty = DependencyProperty.Register(
        nameof(HasFooter), typeof(bool), typeof(Node), new PropertyMetadata(false));

    private int _inputStyleOffset;
    private int _outputStyleOffset;

    public Node()
    {
        DefaultStyleKey = typeof(Node);
        InputGroupStyle.CollectionChanged += (_, args) =>
            SynchronizeGroupStyles(InputItemsControl?.GroupStyle, _inputStyleOffset, args);
        OutputGroupStyle.CollectionChanged += (_, args) =>
            SynchronizeGroupStyles(OutputItemsControl?.GroupStyle, _outputStyleOffset, args);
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

    public DataTemplateSelector? HeaderTemplateSelector
    {
        get => (DataTemplateSelector?)GetValue(HeaderTemplateSelectorProperty);
        set => SetValue(HeaderTemplateSelectorProperty, value);
    }

    public Brush? ContentBrush
    {
        get => (Brush?)GetValue(ContentBrushProperty);
        set => SetValue(ContentBrushProperty, value);
    }

    public Brush? HeaderBrush
    {
        get => (Brush?)GetValue(HeaderBrushProperty);
        set => SetValue(HeaderBrushProperty, value);
    }

    public Brush? FooterBrush
    {
        get => (Brush?)GetValue(FooterBrushProperty);
        set => SetValue(FooterBrushProperty, value);
    }

    public object? Footer
    {
        get => GetValue(FooterProperty);
        set => SetValue(FooterProperty, value);
    }

    public DataTemplate? FooterTemplate
    {
        get => (DataTemplate?)GetValue(FooterTemplateProperty);
        set => SetValue(FooterTemplateProperty, value);
    }

    public DataTemplate? InputConnectorTemplate
    {
        get => (DataTemplate?)GetValue(InputConnectorTemplateProperty);
        set => SetValue(InputConnectorTemplateProperty, value);
    }

    public DataTemplate? OutputConnectorTemplate
    {
        get => (DataTemplate?)GetValue(OutputConnectorTemplateProperty);
        set => SetValue(OutputConnectorTemplateProperty, value);
    }

    public IEnumerable? Input
    {
        get => (IEnumerable?)GetValue(InputProperty);
        set => SetValue(InputProperty, value);
    }

    public IEnumerable? Output
    {
        get => (IEnumerable?)GetValue(OutputProperty);
        set => SetValue(OutputProperty, value);
    }

    public Style? ContentContainerStyle
    {
        get => (Style?)GetValue(ContentContainerStyleProperty);
        set => SetValue(ContentContainerStyleProperty, value);
    }

    public Style? HeaderContainerStyle
    {
        get => (Style?)GetValue(HeaderContainerStyleProperty);
        set => SetValue(HeaderContainerStyleProperty, value);
    }

    public Style? FooterContainerStyle
    {
        get => (Style?)GetValue(FooterContainerStyleProperty);
        set => SetValue(FooterContainerStyleProperty, value);
    }

    public Thickness ContentPadding
    {
        get => (Thickness)GetValue(ContentPaddingProperty);
        set => SetValue(ContentPaddingProperty, value);
    }

    public bool HasHeader => (bool)GetValue(HasHeaderProperty);
    public bool HasFooter => (bool)GetValue(HasFooterProperty);

    public ObservableCollection<GroupStyle> InputGroupStyle { get; } = new();
    public ObservableCollection<GroupStyle> OutputGroupStyle { get; } = new();

    protected ItemsControl? InputItemsControl { get; private set; }
    protected ItemsControl? OutputItemsControl { get; private set; }

    protected override void OnApplyTemplate()
    {
        RemoveGroupStyles(InputItemsControl?.GroupStyle, _inputStyleOffset, InputGroupStyle.Count);
        RemoveGroupStyles(OutputItemsControl?.GroupStyle, _outputStyleOffset, OutputGroupStyle.Count);

        base.OnApplyTemplate();
        InputItemsControl = GetTemplateChild(ElementInputItemsControl) as ItemsControl;
        OutputItemsControl = GetTemplateChild(ElementOutputItemsControl) as ItemsControl;
        _inputStyleOffset = AppendGroupStyles(InputItemsControl?.GroupStyle, InputGroupStyle);
        _outputStyleOffset = AppendGroupStyles(OutputItemsControl?.GroupStyle, OutputGroupStyle);
    }

    private static void OnHeaderChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args) =>
        sender.SetValue(HasHeaderProperty, args.NewValue is not null);

    private static void OnFooterChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args) =>
        sender.SetValue(HasFooterProperty, args.NewValue is not null);

    private static int AppendGroupStyles(IList<GroupStyle>? target, ObservableCollection<GroupStyle> styles)
    {
        if (target is null)
            return 0;

        int offset = target.Count;
        foreach (var style in styles)
            target.Add(style);
        return offset;
    }

    private static void RemoveGroupStyles(IList<GroupStyle>? target, int offset, int count)
    {
        if (target is null)
            return;

        while (count-- > 0 && target.Count > offset)
            target.RemoveAt(offset);
    }

    private static void SynchronizeGroupStyles(IList<GroupStyle>? target, int offset, NotifyCollectionChangedEventArgs args)
    {
        if (target is null)
            return;

        // ObservableCollection reports one item at a time for edits other than Clear.
        switch (args.Action)
        {
            case NotifyCollectionChangedAction.Add:
                target.Insert(offset + args.NewStartingIndex, (GroupStyle)args.NewItems![0]!);
                break;
            case NotifyCollectionChangedAction.Remove:
                target.RemoveAt(offset + args.OldStartingIndex);
                break;
            case NotifyCollectionChangedAction.Replace:
                target[offset + args.NewStartingIndex] = (GroupStyle)args.NewItems![0]!;
                break;
            case NotifyCollectionChangedAction.Move:
                target.RemoveAt(offset + args.OldStartingIndex);
                target.Insert(offset + args.NewStartingIndex, (GroupStyle)args.NewItems![0]!);
                break;
            case NotifyCollectionChangedAction.Reset:
                RemoveGroupStyles(target, offset, target.Count - offset);
                break;
        }
    }
}

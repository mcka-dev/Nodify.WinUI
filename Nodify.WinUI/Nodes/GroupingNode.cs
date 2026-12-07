using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Nodify.Interactivity;
using Windows.Foundation;

namespace Nodify;

/// <summary>Groups graph items that are contained within its bounds.</summary>
[TemplatePart(Name = ElementHeader, Type = typeof(FrameworkElement))]
[TemplatePart(Name = ElementContent, Type = typeof(FrameworkElement))]
[TemplatePart(Name = ElementResizeThumb, Type = typeof(Thumb))]
public partial class GroupingNode : ContentControl
{
    protected const string ElementHeader = "PART_Header";
    protected const string ElementContent = "PART_Content";

    public static readonly DependencyProperty HeaderProperty = DependencyProperty.Register(
        nameof(Header), typeof(object), typeof(GroupingNode), new PropertyMetadata(null));
    public static readonly DependencyProperty HeaderTemplateProperty = DependencyProperty.Register(
        nameof(HeaderTemplate), typeof(DataTemplate), typeof(GroupingNode), new PropertyMetadata(null));
    public static readonly DependencyProperty HeaderTemplateSelectorProperty = DependencyProperty.Register(
        nameof(HeaderTemplateSelector), typeof(DataTemplateSelector), typeof(GroupingNode), new PropertyMetadata(null));
    public static readonly DependencyProperty HeaderBrushProperty = DependencyProperty.Register(
        nameof(HeaderBrush), typeof(Brush), typeof(GroupingNode), new PropertyMetadata(null));
    public static readonly DependencyProperty ActualSizeProperty = DependencyProperty.Register(
        nameof(ActualSize), typeof(Size), typeof(GroupingNode), new PropertyMetadata(default(Size), OnActualSizeChanged));
    public static readonly DependencyProperty MovementModeProperty = DependencyProperty.Register(
        nameof(MovementMode), typeof(GroupingMovementMode), typeof(GroupingNode), new PropertyMetadata(GroupingMovementMode.Group));
    public static readonly DependencyProperty IsContentHitTestVisibleProperty = DependencyProperty.Register(
        nameof(IsContentHitTestVisible), typeof(bool), typeof(GroupingNode), new PropertyMetadata(true));

    private Size? _selectionSizeBeforeAttach;
    private Size? _headerSelectionSize;
    private int _zIndexBeforeAttach;
    private long _zIndexToken;
    protected ItemContainer? Container { get; private set; }
    protected NodifyEditor? Editor => Container?.SelectionOwner;
    protected FrameworkElement? HeaderControl;
    protected FrameworkElement? ContentControl;

    public GroupingNode()
    {
        DefaultStyleKey = typeof(GroupingNode);
        Loaded += (_, _) => AttachToContainer();
        Unloaded += (_, _) => DetachFromContainer();
        SizeChanged += (_, _) => UpdateHeaderSelectionSize();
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

    public Brush? HeaderBrush
    {
        get => (Brush?)GetValue(HeaderBrushProperty);
        set => SetValue(HeaderBrushProperty, value);
    }

    public new Size ActualSize
    {
        get => (Size)GetValue(ActualSizeProperty);
        set => SetValue(ActualSizeProperty, value);
    }

    public GroupingMovementMode MovementMode
    {
        get => (GroupingMovementMode)GetValue(MovementModeProperty);
        set => SetValue(MovementModeProperty, value);
    }

    public bool IsContentHitTestVisible
    {
        get => (bool)GetValue(IsContentHitTestVisibleProperty);
        set => SetValue(IsContentHitTestVisibleProperty, value);
    }

    public EditorGestures ActualGestures => Editor?.ActualGestures ?? EditorGestures.Mappings;

    protected override void OnApplyTemplate()
    {
        DetachResizeThumb();
        if (HeaderControl != null)
        {
            HeaderControl.PointerPressed -= OnHeaderPointerPressed;
            HeaderControl.SizeChanged -= OnHeaderSizeChanged;
        }
        base.OnApplyTemplate();
        HeaderControl = GetTemplateChild(ElementHeader) as FrameworkElement;
        ContentControl = GetTemplateChild(ElementContent) as FrameworkElement;
        AttachResizeThumb();
        if (HeaderControl != null)
        {
            HeaderControl.PointerPressed += OnHeaderPointerPressed;
            HeaderControl.SizeChanged += OnHeaderSizeChanged;
        }
        if (IsLoaded)
            AttachToContainer();
    }

    private static void OnActualSizeChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var group = (GroupingNode)sender;
        var size = (Size)args.NewValue;
        group.Width = size.Width;
        group.Height = size.Height;
    }

    private void AttachToContainer()
    {
        DependencyObject? parent = VisualTreeHelper.GetParent(this);
        while (parent != null && parent is not (ItemContainer or NodifyEditor))
            parent = VisualTreeHelper.GetParent(parent);

        if (parent is ItemContainer container && !ReferenceEquals(Container, container))
        {
            DetachFromContainer();
            Container = container;
            container.GroupingContent = this;
            _selectionSizeBeforeAttach = container.DesiredSizeForSelection;
            _zIndexBeforeAttach = Canvas.GetZIndex(container);
            _zIndexToken = RegisterPropertyChangedCallback(Canvas.ZIndexProperty, (_, _) =>
                Canvas.SetZIndex(container, Canvas.GetZIndex(this)));
            Canvas.SetZIndex(container, Canvas.GetZIndex(this));
        }
        UpdateHeaderSelectionSize();
    }

    private void DetachFromContainer()
    {
        if (Container is not { } container)
            return;

        UnregisterPropertyChangedCallback(Canvas.ZIndexProperty, _zIndexToken);
        if (ReferenceEquals(container.GroupingContent, this))
        {
            container.GroupingContent = null;
            if (container.DesiredSizeForSelection == _headerSelectionSize)
                container.DesiredSizeForSelection = _selectionSizeBeforeAttach;
            if (Canvas.GetZIndex(container) == Canvas.GetZIndex(this))
                Canvas.SetZIndex(container, _zIndexBeforeAttach);
        }
        Container = null;
    }

    private void OnHeaderSizeChanged(object sender, SizeChangedEventArgs args) => UpdateHeaderSelectionSize();

    private void UpdateHeaderSelectionSize()
    {
        if (Container is { } container)
        {
            _headerSelectionSize = new Size(ActualWidth, System.Math.Max(HeaderControl?.ActualHeight ?? 30, MinHeight));
            container.DesiredSizeForSelection = _headerSelectionSize;
        }
    }

    private void OnHeaderPointerPressed(object sender, PointerRoutedEventArgs args)
    {
        if (Container is not { } container || Editor is not { } editor)
            return;
        var input = new InputEventArgs(InputEventKind.PointerPressed, args);
        var gestures = ActualGestures.ItemContainer;
        if (!gestures.Drag.Matches(this, input))
            return;

        bool moveContent = (MovementMode == GroupingMovementMode.Group) !=
            (args.KeyModifiers == ActualGestures.GroupingNode.SwitchMovementMode);
        var area = new Rect(container.Location, RenderSize);
        switch (gestures.Selection.Match(this, input))
        {
            case SelectionType.Append:
                editor.SelectArea(area, append: true, fit: true);
                break;
            case SelectionType.Remove:
                editor.UnselectArea(area, fit: true);
                break;
            case SelectionType.Invert when container.IsSelected:
                editor.UnselectArea(area, fit: true);
                container.IsSelected = true;
                break;
            case SelectionType.Invert:
                editor.SelectArea(area, append: true, fit: true);
                break;
            default:
                editor.SelectArea(area, append: container.IsSelected, fit: true);
                break;
        }

        if (!moveContent)
        {
            editor.UnselectArea(area, fit: true);
            container.IsSelected = true;
        }
    }

    public void ToggleContentSelection()
    {
        if (Container is not { } container || Editor is not { } editor)
            return;
        var area = new Rect(container.Location, RenderSize);
        if (editor.SelectedContainers.Any(item => item != container && Contains(area, item.Bounds)))
        {
            editor.UnselectArea(area, fit: true);
            container.IsSelected = true;
        }
        else
            editor.SelectArea(area, append: true, fit: true);
    }

    private static bool Contains(Rect area, Rect bounds) =>
        area.Left <= bounds.Left && area.Right >= bounds.Right && area.Top <= bounds.Top && area.Bottom >= bounds.Bottom;
}

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Nodify.Automation;
using Nodify.Interactivity;
using Windows.Foundation;

namespace Nodify;

public partial class ItemContainer : IKeyboardFocusTarget<ItemContainer>
{
    public static readonly DependencyProperty IsSelectableProperty = DependencyProperty.Register(
        nameof(IsSelectable), typeof(bool), typeof(ItemContainer), new PropertyMetadata(true));
    public static readonly DependencyProperty IsDraggableProperty = DependencyProperty.Register(
        nameof(IsDraggable), typeof(bool), typeof(ItemContainer), new PropertyMetadata(true, (item, _) =>
            ((ItemContainer)item).SelectionOwner?.RefreshCommandAvailability()));
    public static readonly DependencyProperty IsPreviewingSelectionProperty = DependencyProperty.Register(
        nameof(IsPreviewingSelection), typeof(bool?), typeof(ItemContainer), new PropertyMetadata(null,
            (d, _) => ((ItemContainer)d).UpdateSelectionVisual()));
    public static readonly DependencyProperty DesiredSizeForSelectionProperty = DependencyProperty.Register(
        nameof(DesiredSizeForSelection), typeof(Size?), typeof(ItemContainer), new PropertyMetadata(null));

    internal NodifyEditor? SelectionOwner { get; set; }

    public bool IsSelectable
    {
        get => (bool)GetValue(IsSelectableProperty);
        set => SetValue(IsSelectableProperty, value);
    }

    public bool IsDraggable
    {
        get => (bool)GetValue(IsDraggableProperty);
        set => SetValue(IsDraggableProperty, value);
    }

    public bool? IsPreviewingSelection
    {
        get => (bool?)GetValue(IsPreviewingSelectionProperty);
        internal set => SetValue(IsPreviewingSelectionProperty, value);
    }

    public Size? DesiredSizeForSelection
    {
        get => (Size?)GetValue(DesiredSizeForSelectionProperty);
        set => SetValue(DesiredSizeForSelectionProperty, value);
    }

    public Rect Bounds => new(Location, DesiredSizeForSelection ?? RenderSize);
    ItemContainer IKeyboardFocusTarget<ItemContainer>.Element => this;

    protected override AutomationPeer OnCreateAutomationPeer() => new Nodify.Automation.ItemContainerAutomationPeer(this);

    protected internal virtual bool IsSelectableLocation(Point position)
    {
        var bounds = Bounds;
        return position.X >= 0 && position.Y >= 0 && position.X <= bounds.Width && position.Y <= bounds.Height;
    }

    public virtual bool IsSelectableInArea(Rect area, bool isContained)
    {
        var bounds = Bounds;
        if (isContained)
            return area.Left <= bounds.Left && area.Right >= bounds.Right && area.Top <= bounds.Top && area.Bottom >= bounds.Bottom;
        return area.Left <= bounds.Right && area.Right >= bounds.Left && area.Top <= bounds.Bottom && area.Bottom >= bounds.Top;
    }

    private static void OnIsSelectedChanged(DependencyObject d, DependencyPropertyChangedEventArgs args)
    {
        var item = (ItemContainer)d;
        if ((bool)args.NewValue && !item.IsSelectable)
        {
            item.IsSelected = false;
            return;
        }
        item.UpdateSelectionVisual();
        item.SelectionOwner?.OnContainerSelectionChanged(item);
        GraphSelectionItemAutomationPeer.NotifySelectionChanged(item, (bool)args.OldValue, item.IsSelected);
    }

    public void Select(SelectionType type)
    {
        switch (type)
        {
            case SelectionType.Append:
                IsSelected = true;
                break;
            case SelectionType.Remove:
                IsSelected = false;
                break;
            case SelectionType.Invert:
                IsSelected = !IsSelected;
                break;
            case SelectionType.Replace:
                SelectionOwner?.Select(this);
                break;
        }
    }

    public void BeginDragging()
    {
        if (!IsSelected)
            Select(SelectionType.Replace);
        SelectionOwner?.BeginDragging();
    }

    public void UpdateDragging(Point amount) => SelectionOwner?.UpdateDragging(amount);
    public void EndDragging() => SelectionOwner?.EndDragging();
    public void CancelDragging() => SelectionOwner?.CancelDragging();
}

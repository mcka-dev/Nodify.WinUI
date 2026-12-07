using System;
using System.Collections.Generic;
using System.Windows.Input;
using Microsoft.UI.Xaml;
using Nodify.Events;
using Windows.Foundation;

namespace Nodify;

public partial class NodifyEditor
{
    public static readonly DependencyProperty GridCellSizeProperty = DependencyProperty.Register(
        nameof(GridCellSize), typeof(uint), typeof(NodifyEditor), new PropertyMetadata(1u, (d, e) =>
        {
            if ((uint)e.NewValue == 0)
                d.SetValue(GridCellSizeProperty, 1u);
        }));
    public static readonly DependencyProperty IsDraggingProperty = DependencyProperty.Register(
        nameof(IsDragging), typeof(bool), typeof(NodifyEditor), new PropertyMetadata(false));
    public static readonly DependencyProperty ItemsDragStartedCommandProperty = DependencyProperty.Register(
        nameof(ItemsDragStartedCommand), typeof(ICommand), typeof(NodifyEditor), new PropertyMetadata(null));
    public static readonly DependencyProperty ItemsDragCompletedCommandProperty = DependencyProperty.Register(
        nameof(ItemsDragCompletedCommand), typeof(ICommand), typeof(NodifyEditor), new PropertyMetadata(null));

    public uint GridCellSize
    {
        get => (uint)GetValue(GridCellSizeProperty);
        set => SetValue(GridCellSizeProperty, Math.Max(1u, value));
    }

    public bool IsDragging
    {
        get => (bool)GetValue(IsDraggingProperty);
        private set
        {
            SetValue(IsDraggingProperty, value);
            ExecuteEditorCommand(value ? ItemsDragStartedCommand : ItemsDragCompletedCommand);
        }
    }

    /// <summary>Gets whether the editor is updating several containers in one layout pass.</summary>
    public bool IsBulkUpdatingItems { get; protected set; }

    public ICommand? ItemsDragStartedCommand
    {
        get => (ICommand?)GetValue(ItemsDragStartedCommandProperty);
        set => SetValue(ItemsDragStartedCommandProperty, value);
    }

    public ICommand? ItemsDragCompletedCommand
    {
        get => (ICommand?)GetValue(ItemsDragCompletedCommandProperty);
        set => SetValue(ItemsDragCompletedCommandProperty, value);
    }

    public static bool AllowDraggingCancellation { get; set; } = true;
    public static bool EnableDraggingContainersOptimizations { get; set; } = true;
    public static bool EnableSnappingCorrection { get; set; } = true;
    public static double MouseActionSuppressionThreshold { get; set; } = 12;

    public event EventHandler<ItemsMovedEventArgs> ItemsMoved
    {
        add => AddItemsMovedHandler(this, value);
        remove => RemoveItemsMovedHandler(this, value);
    }

    public static void AddItemsMovedHandler(UIElement target, EventHandler<ItemsMovedEventArgs> handler, bool handledEventsToo = false) =>
        EditorEventRoute<ItemsMovedEventArgs>.Add(target, handler, handledEventsToo);

    public static void RemoveItemsMovedHandler(UIElement target, EventHandler<ItemsMovedEventArgs> handler) =>
        EditorEventRoute<ItemsMovedEventArgs>.Remove(target, handler);

    private List<ItemContainer>? _dragItems;
    private uint _dragGrid;
    private bool _delayedDrag;
    private Point _dragRemainder;
    private Point _dragOffset;

    public double SnapToGrid(double value) => Math.Floor(value / GridCellSize) * GridCellSize;
    public void BeginDragging() => BeginDragging(SelectedContainers);

    public void BeginDragging(IEnumerable<ItemContainer> containers)
    {
        if (IsDragging)
            return;
        ArgumentNullException.ThrowIfNull(containers);
        var items = new List<ItemContainer>();
        foreach (var container in containers)
            if (container.IsDraggable)
                items.Add(container);
        _dragItems = items;
        _dragGrid = GridCellSize;
        _delayedDrag = EnableDraggingContainersOptimizations;
        _dragRemainder = _dragOffset = default;
        IsDragging = true;
    }

    public void UpdateDragging(Point amount)
    {
        if (_dragItems == null)
            return;
        double x = _dragRemainder.X + amount.X;
        double y = _dragRemainder.Y + amount.Y;
        var delta = new Point(Math.Truncate(x / _dragGrid) * _dragGrid, Math.Truncate(y / _dragGrid) * _dragGrid);
        _dragRemainder = new Point(x - delta.X, y - delta.Y);
        if (delta == default)
            return;
        _dragOffset = new Point(_dragOffset.X + delta.X, _dragOffset.Y + delta.Y);
        foreach (var container in _dragItems)
        {
            if (_delayedDrag)
            {
                container.SetPreviewOffset(_dragOffset);
                container.OnPreviewLocationChanged(container.PreviewLocation);
            }
            else
                container.Location = new Point(container.Location.X + delta.X, container.Location.Y + delta.Y);
        }
    }

    public void EndDragging()
    {
        if (_dragItems is not { } items)
            return;
        _dragItems = null;
        var offset = _dragOffset;
        var models = new object?[items.Count];
        IsBulkUpdatingItems = true;
        try
        {
            for (int i = 0; i < items.Count; i++)
            {
                var container = items[i];
                models[i] = container.DataContext;
                var location = container.PreviewLocation;
                container.SetPreviewOffset(default);
                if (EnableSnappingCorrection && (!_delayedDrag || offset != default))
                    location = new Point(Math.Floor(location.X / _dragGrid) * _dragGrid, Math.Floor(location.Y / _dragGrid) * _dragGrid);
                container.Location = location;
            }
        }
        finally
        {
            EndBulkMove();
            IsDragging = false;
        }
        var args = new ItemsMovedEventArgs(this, models, offset);
        EditorEventRoute<ItemsMovedEventArgs>.Raise(this, args);
    }

    private void EndBulkMove()
    {
        IsBulkUpdatingItems = false;
        ItemsPanelRoot?.InvalidateArrange();
    }

    public void CancelDragging()
    {
        if (_dragItems is not { } items)
            return;
        if (!AllowDraggingCancellation)
        {
            EndDragging();
            return;
        }
        _dragItems = null;
        foreach (var container in items)
        {
            if (_delayedDrag)
            {
                container.SetPreviewOffset(default);
                container.OnPreviewLocationChanged(container.Location);
            }
            else
                container.Location = new Point(container.Location.X - _dragOffset.X, container.Location.Y - _dragOffset.Y);
        }
        IsDragging = false;
    }
}

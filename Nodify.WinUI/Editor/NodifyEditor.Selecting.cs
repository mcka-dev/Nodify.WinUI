using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Windows.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;

namespace Nodify;

[TemplatePart(Name = SelectionRectanglePart, Type = typeof(Rectangle))]
public partial class NodifyEditor
{
    private const string SelectionRectanglePart = "PART_SelectionRectangle";
    private readonly Dictionary<ItemContainer, object> _realizedItems = new();
    private readonly List<object> _selectedModels = new();
    private List<(ItemContainer Container, object Model, bool Selected)>? _initialSelection;
    private INotifyCollectionChanged? _observedSelection;
    private bool _updatingSelectionSource;
    private Rectangle? _selectionRectangle;
    private Point _selectionStart;
    private Point _selectionEnd;
    private SelectionType _selectionType;
    private bool _previewInRealtime;

    public static readonly DependencyProperty SelectedItemsProperty = DependencyProperty.Register(
        nameof(SelectedItems), typeof(IList), typeof(NodifyEditor), new PropertyMetadata(null, OnSelectionSourceChanged));
    public static readonly DependencyProperty IsSelectingProperty = DependencyProperty.Register(
        nameof(IsSelecting), typeof(bool), typeof(NodifyEditor), new PropertyMetadata(false));
    public static readonly DependencyProperty SelectedAreaProperty = DependencyProperty.Register(
        nameof(SelectedArea), typeof(Rect), typeof(NodifyEditor), new PropertyMetadata(default(Rect)));
    public static readonly DependencyProperty EnableRealtimeSelectionProperty = DependencyProperty.Register(
        nameof(EnableRealtimeSelection), typeof(bool), typeof(NodifyEditor), new PropertyMetadata(false));
    public static readonly DependencyProperty CanSelectMultipleItemsProperty = DependencyProperty.Register(
        nameof(CanSelectMultipleItems), typeof(bool), typeof(NodifyEditor), new PropertyMetadata(true, (d, e) =>
        {
            if (!(bool)e.NewValue)
                ((NodifyEditor)d).RetainFirstSelectedItem();
        }));
    public static readonly DependencyProperty SelectionRectangleStyleProperty = DependencyProperty.Register(
        nameof(SelectionRectangleStyle), typeof(Style), typeof(NodifyEditor), new PropertyMetadata(null));
    public static readonly DependencyProperty ItemsSelectStartedCommandProperty = DependencyProperty.Register(
        nameof(ItemsSelectStartedCommand), typeof(ICommand), typeof(NodifyEditor), new PropertyMetadata(null));
    public static readonly DependencyProperty ItemsSelectCompletedCommandProperty = DependencyProperty.Register(
        nameof(ItemsSelectCompletedCommand), typeof(ICommand), typeof(NodifyEditor), new PropertyMetadata(null));

    public IList? SelectedItems
    {
        get => (IList?)GetValue(SelectedItemsProperty);
        set => SetValue(SelectedItemsProperty, value);
    }

    public bool IsSelecting
    {
        get => (bool)GetValue(IsSelectingProperty);
        private set
        {
            if (IsSelecting == value)
                return;
            SetValue(IsSelectingProperty, value);
            UpdateSelectionRectangle();
            ExecuteEditorCommand(value ? ItemsSelectStartedCommand : ItemsSelectCompletedCommand);
        }
    }

    public Rect SelectedArea
    {
        get => (Rect)GetValue(SelectedAreaProperty);
        private set
        {
            SetValue(SelectedAreaProperty, value);
            UpdateSelectionRectangle();
        }
    }

    public bool EnableRealtimeSelection
    {
        get => (bool)GetValue(EnableRealtimeSelectionProperty);
        set => SetValue(EnableRealtimeSelectionProperty, value);
    }

    public bool CanSelectMultipleItems
    {
        get => (bool)GetValue(CanSelectMultipleItemsProperty);
        set => SetValue(CanSelectMultipleItemsProperty, value);
    }

    public Style? SelectionRectangleStyle
    {
        get => (Style?)GetValue(SelectionRectangleStyleProperty);
        set => SetValue(SelectionRectangleStyleProperty, value);
    }

    public ICommand? ItemsSelectStartedCommand
    {
        get => (ICommand?)GetValue(ItemsSelectStartedCommandProperty);
        set => SetValue(ItemsSelectStartedCommandProperty, value);
    }

    public ICommand? ItemsSelectCompletedCommand
    {
        get => (ICommand?)GetValue(ItemsSelectCompletedCommandProperty);
        set => SetValue(ItemsSelectCompletedCommandProperty, value);
    }

    public static bool AllowSelectionCancellation { get; set; } = true;
    public int SelectedContainersCount => _selectedModels.Count;

    protected internal IReadOnlyList<ItemContainer> SelectedContainers
    {
        get
        {
            var result = new List<ItemContainer>(_selectedModels.Count);
            foreach (object model in _selectedModels)
                if (ContainerFromItem(model) is ItemContainer container)
                    result.Add(container);
            return result;
        }
    }

    private void ExecuteEditorCommand(ICommand? command)
    {
        if (command?.CanExecute(DataContext) == true)
            command.Execute(DataContext);
    }

    private void InitializeSelection()
    {
        Loaded += (_, _) =>
        {
            ObserveSelection(SelectedItems as INotifyCollectionChanged);
            if (SelectedItems != null)
                ReadSelectionSource();
        };
        Unloaded += (_, _) =>
        {
            ObserveSelection(null);
            CancelSelecting();
            if (IsPushingItems)
                CancelPushingItems();
            else
                CancelDragging();
        };
    }

    private void AttachSelectionRectangle()
    {
        _selectionRectangle = GetTemplateChild(SelectionRectanglePart) as Rectangle;
        UpdateSelectionRectangle();
    }

    private void UpdateSelectionRectangle()
    {
        if (_selectionRectangle is not { } rectangle)
            return;
        var area = SelectedArea;
        Canvas.SetLeft(rectangle, area.X);
        Canvas.SetTop(rectangle, area.Y);
        rectangle.Width = area.Width;
        rectangle.Height = area.Height;
        rectangle.Visibility = IsSelecting ? Visibility.Visible : Visibility.Collapsed;
    }

    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        if (element is ItemContainer container)
        {
            _realizedItems[container] = item;
            container.SelectionOwner = this;
            if (_selectedModels.Contains(item) || SelectedItems?.Contains(item) == true)
                container.IsSelected = true;
            if (container.IsSelected)
                ChangeModelSelection(item, true);
        }
    }

    protected override void ClearContainerForItemOverride(DependencyObject element, object item)
    {
        if (element is ItemContainer container && _realizedItems.Remove(container))
        {
            // End the transaction before a recycled visual can acquire another model.
            if (_dragItems?.Contains(container) == true)
            {
                if (IsPushingItems)
                    CancelPushingItems();
                else
                    CancelDragging();
            }
            container.IsPreviewingSelection = null;
            container.SelectionOwner = null;
            if (!ReferenceEquals(container, item))
                container.IsSelected = false;
            if (!Items.Contains(item))
                ChangeModelSelection(item, false);
        }
        base.ClearContainerForItemOverride(element, item);
    }

    private static void OnSelectionSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var editor = (NodifyEditor)d;
        editor.ObserveSelection(editor.IsLoaded ? e.NewValue as INotifyCollectionChanged : null);
        editor.ReadSelectionSource();
    }

    private void ObserveSelection(INotifyCollectionChanged? source)
    {
        if (ReferenceEquals(_observedSelection, source))
            return;
        if (_observedSelection != null)
            _observedSelection.CollectionChanged -= OnBoundSelectionChanged;
        _observedSelection = source;
        if (source != null)
            source.CollectionChanged += OnBoundSelectionChanged;
    }

    private void OnBoundSelectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (!_updatingSelectionSource)
            ReadSelectionSource();
    }

    private void ReadSelectionSource()
    {
        _updatingSelectionSource = true;
        try
        {
            _selectedModels.Clear();
            if (SelectedItems is { } source)
                foreach (object? item in source)
                    if (item != null && Items.Contains(item) && !_selectedModels.Contains(item))
                    {
                        _selectedModels.Add(item);
                        if (!CanSelectMultipleItems)
                            break;
                    }

            var selected = new HashSet<object>(_selectedModels);
            foreach (var (container, model) in SnapshotContainers())
                if (OwnsContainer(container, model))
                    container.IsSelected = selected.Contains(model);
        }
        finally
        {
            _updatingSelectionSource = false;
        }
        RefreshCommandAvailability();
    }

    internal void OnContainerSelectionChanged(ItemContainer container)
    {
        if (_updatingSelectionSource || !_realizedItems.TryGetValue(container, out object? model))
            return;
        if (container.IsSelected && !CanSelectMultipleItems)
            DeselectOthers(container);
        ChangeModelSelection(model, container.IsSelected);
    }

    private void ChangeModelSelection(object model, bool selected)
    {
        if (selected)
        {
            if (_selectedModels.Contains(model))
                return;
            _selectedModels.Add(model);
        }
        else if (!_selectedModels.Remove(model))
            return;

        if (SelectedItems is not { } source || _updatingSelectionSource)
        {
            RefreshCommandAvailability();
            return;
        }
        _updatingSelectionSource = true;
        try
        {
            if (selected && !source.Contains(model))
                source.Add(model);
            else if (!selected)
                source.Remove(model);
        }
        finally
        {
            _updatingSelectionSource = false;
        }
        RefreshCommandAvailability();
    }

    private void RetainFirstSelectedItem()
    {
        if (_selectedModels.Count > 1)
            DeselectOthers(ContainerFromItem(_selectedModels[0]) as ItemContainer);
    }

    private void DeselectOthers(ItemContainer? except)
    {
        foreach (var container in SelectedContainers)
            if (!ReferenceEquals(container, except))
                container.IsSelected = false;
    }

    public void Select(ItemContainer container)
    {
        if (!_realizedItems.ContainsKey(container) || !container.IsSelectable)
            return;
        DeselectOthers(container);
        container.IsSelected = true;
        UnselectAllConnections();
    }

    public void UnselectAll() => DeselectOthers(null);

    public void SelectArea(Rect area, bool append = false, bool fit = false) =>
        ApplyArea(area, append ? SelectionType.Append : SelectionType.Replace, fit);

    public void UnselectArea(Rect area, bool fit = false) => ApplyArea(area, SelectionType.Remove, fit);
    public void InvertSelection(Rect area, bool fit = false) => ApplyArea(area, SelectionType.Invert, fit);

    // Selection callbacks can remove nodes or replace ItemsSource on the UI thread.
    private List<KeyValuePair<ItemContainer, object>> SnapshotContainers() => new(_realizedItems);

    private bool OwnsContainer(ItemContainer container, object model) =>
        _realizedItems.TryGetValue(container, out object? current) && ReferenceEquals(model, current);

    private void ApplyArea(Rect area, SelectionType mode, bool fit)
    {
        IsSelecting = true;
        foreach (var (container, model) in SnapshotContainers())
        {
            if (!OwnsContainer(container, model))
                continue;
            bool hit = container.IsSelectable && container.IsSelectableInArea(area, fit);
            container.IsSelected = SelectionResult(mode, container.IsSelected, hit);
        }
        IsSelecting = false;
    }

    private static bool SelectionResult(SelectionType mode, bool selected, bool hit) => mode switch
    {
        SelectionType.Replace => hit,
        SelectionType.Append => selected || hit,
        SelectionType.Remove => selected && !hit,
        SelectionType.Invert => selected != hit,
        _ => throw new ArgumentOutOfRangeException(nameof(mode))
    };

    public void BeginSelecting(SelectionType type = SelectionType.Replace) => BeginSelecting(MouseLocation, type);

    public void BeginSelecting(Point location, SelectionType type = SelectionType.Replace)
    {
        if (IsSelecting)
            return;
        _initialSelection = new(_realizedItems.Count);
        foreach (var (container, model) in _realizedItems)
            if (container.IsSelectable)
                _initialSelection.Add((container, model, container.IsSelected));
        _selectionStart = _selectionEnd = location;
        _selectionType = type;
        _previewInRealtime = EnableRealtimeSelection;
        SelectedArea = default;
        IsSelecting = true;
    }

    public void UpdateSelection(Point location)
    {
        if (!IsSelecting)
            return;
        _selectionEnd = location;
        SelectedArea = new Rect(_selectionStart, location);
        if (_previewInRealtime)
            PreviewArea();
    }

    public void UpdateSelection(System.Numerics.Vector2 amount) =>
        UpdateSelection(new Point(_selectionEnd.X + amount.X, _selectionEnd.Y + amount.Y));

    private void PreviewArea()
    {
        var area = SelectedArea;
        if (_initialSelection == null)
            return;
        foreach (var (container, model, initiallySelected) in _initialSelection)
        {
            if (!OwnsContainer(container, model))
                continue;
            bool hit = container.IsSelectableInArea(area, false);
            if (area == default && _selectionType is SelectionType.Replace or SelectionType.Append)
                hit = false;
            // WPF leaves nodes outside a Remove gesture untouched until they enter its area.
            if (_selectionType == SelectionType.Remove && !initiallySelected && !hit)
                continue;
            container.IsPreviewingSelection = SelectionResult(_selectionType, initiallySelected, hit);
        }
    }

    public void EndSelecting()
    {
        if (!IsSelecting)
            return;
        if (_selectionType == SelectionType.Replace)
            UnselectAllConnections();
        PreviewArea();
        _initialSelection = null;
        // The WPF completion command observes the old selection and the final preview.
        IsSelecting = false;
        foreach (var (container, model) in SnapshotContainers())
        {
            if (!OwnsContainer(container, model))
                continue;
            if (container.IsPreviewingSelection is bool select)
                container.IsSelected = select;
            container.IsPreviewingSelection = null;
        }
    }

    public void CancelSelecting()
    {
        if (!IsSelecting)
            return;
        if (!AllowSelectionCancellation)
        {
            EndSelecting();
            return;
        }
        if (_initialSelection != null)
            foreach (var (container, model, _) in _initialSelection)
                if (OwnsContainer(container, model))
                    container.IsPreviewingSelection = null;
        _initialSelection = null;
        IsSelecting = false;
    }
}

using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Nodify;

/// <summary>Realizes connection visuals and synchronizes their selected models.</summary>
public partial class ConnectionsMultiSelector : ItemsControl
{
    private readonly Dictionary<ConnectionContainer, object> _realized = new();
    private INotifyCollectionChanged? _observedSelection;
    private bool _syncing;
    private bool _detachedFromEditor;

    public static readonly DependencyProperty SelectedItemsProperty = DependencyProperty.Register(
        nameof(SelectedItems), typeof(IList), typeof(ConnectionsMultiSelector),
        new PropertyMetadata(null, (sender, args) => ((ConnectionsMultiSelector)sender).RefreshSelectionSource(args.OldValue != null)));
    public static readonly DependencyProperty CanSelectMultipleItemsProperty = DependencyProperty.Register(
        nameof(CanSelectMultipleItems), typeof(bool), typeof(ConnectionsMultiSelector),
        new PropertyMetadata(true, (sender, _) => ((ConnectionsMultiSelector)sender).RefreshSelection()));

    public ConnectionsMultiSelector()
    {
        DefaultStyleKey = typeof(ConnectionsMultiSelector);
        Loaded += (_, _) => RefreshSelectionSource();
        Unloaded += (_, _) => SetSelectionObserver(null);
    }

    public NodifyEditor? Editor { get; private set; }

    internal void SetEditor(NodifyEditor? editor)
    {
        if (ReferenceEquals(Editor, editor))
            return;

        Editor = editor;
        _detachedFromEditor = editor == null;
        SetSelectionObserver(!_detachedFromEditor && IsLoaded ? SelectedItems as INotifyCollectionChanged : null);
    }

    public IList? SelectedItems
    {
        get => (IList?)GetValue(SelectedItemsProperty);
        set => SetValue(SelectedItemsProperty, value);
    }

    public bool CanSelectMultipleItems
    {
        get => (bool)GetValue(CanSelectMultipleItemsProperty);
        set => SetValue(CanSelectMultipleItemsProperty, value);
    }

    protected internal IReadOnlyCollection<ConnectionContainer> ConnectionContainers => _realized.Keys;

    protected override bool IsItemItsOwnContainerOverride(object item) => item is ConnectionContainer;

    protected override DependencyObject GetContainerForItemOverride() => new ConnectionContainer(this);

    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        if (element is ConnectionContainer container)
        {
            container.Selector = this;
            _realized[container] = item;
            ApplyModelSelection(container);
            container.Loaded += OnContainerLoaded;
        }
    }

    protected override void ClearContainerForItemOverride(DependencyObject element, object item)
    {
        if (element is ConnectionContainer container)
        {
            container.Loaded -= OnContainerLoaded;
            _realized.Remove(container);
            container.IsSelected = false;
            container.Selector = null;
            if (container.FocusState != FocusState.Unfocused)
                Editor?.Focus(FocusState.Programmatic);
            if (!_syncing && !_detachedFromEditor &&
                SelectedItems is { IsReadOnly: false, IsFixedSize: false } selected &&
                selected.Contains(item) && !IsModelStillInSource(item))
                selected.Remove(item);
        }
        base.ClearContainerForItemOverride(element, item);
    }

    private bool IsModelStillInSource(object item)
    {
        if (Editor is not { } editor)
            return Items.Contains(item);
        if (editor.Connections is not { } source)
            return false;
        if (source is IList list)
            return list.Contains(item);
        return source.Cast<object>().Contains(item);
    }

    public void Select(ConnectionContainer container)
    {
        if (!_realized.ContainsKey(container) || !container.IsSelectable)
            return;

        foreach (var realized in _realized.Keys.ToArray())
            if (!ReferenceEquals(realized, container) && _realized.ContainsKey(realized))
                realized.IsSelected = false;
        if (_realized.ContainsKey(container))
        {
            container.IsSelected = true;
            Editor?.UnselectAll();
        }
    }

    internal void SelectModel(object? item)
    {
        if (item == null)
        {
            UnselectAll();
            return;
        }

        foreach (var (container, model) in _realized)
            if (Equals(item, model) && container.IsSelectable)
            {
                Select(container);
                return;
            }
    }

    public void UnselectAll()
    {
        foreach (var container in _realized.Keys.ToArray())
            if (_realized.ContainsKey(container))
                container.IsSelected = false;
        if (!_detachedFromEditor && SelectedItems is { IsReadOnly: false, IsFixedSize: false } selected)
            selected.Clear();
    }

    internal void ApplyModelSelection(ConnectionContainer container)
    {
        if (!_realized.TryGetValue(container, out object? item))
            return;
        if (SelectedItems is { } selected)
            container.IsSelected = CanSelectMultipleItems ? selected.Contains(item) : selected.Count > 0 && Equals(selected[0], item);
        else if (container.IsSelectable && Equals(Editor?.SelectedConnection, item))
            container.IsSelected = true;
    }

    internal void OnContainerSelectionChanged(ConnectionContainer container, bool selected)
    {
        if (_syncing || _detachedFromEditor || !_realized.TryGetValue(container, out object? item))
            return;

        _syncing = true;
        try
        {
            if (selected && !CanSelectMultipleItems)
                foreach (var other in _realized.Keys.ToArray())
                    if (!ReferenceEquals(container, other) && _realized.ContainsKey(other))
                        other.IsSelected = false;
            if (SelectedItems is not { IsReadOnly: false, IsFixedSize: false } list)
                return;
            if (selected)
            {
                if (!CanSelectMultipleItems)
                    list.Clear();
                if (!list.Contains(item))
                    list.Add(item);
            }
            else
                list.Remove(item);
        }
        finally
        {
            _syncing = false;
            PublishSelectedConnection();
        }
    }

    private void OnContainerLoaded(object sender, RoutedEventArgs args) => ApplyModelSelection((ConnectionContainer)sender);

    private void RefreshSelectionSource(bool targetChanged = false)
    {
        SetSelectionObserver(!_detachedFromEditor && IsLoaded ? SelectedItems as INotifyCollectionChanged : null);
        if (targetChanged && SelectedItems == null)
            UnselectAll();
        else
            RefreshSelection();
    }

    private void SetSelectionObserver(INotifyCollectionChanged? observer)
    {
        if (ReferenceEquals(observer, _observedSelection))
            return;
        if (_observedSelection != null)
            _observedSelection.CollectionChanged -= OnSelectedItemsChanged;
        _observedSelection = observer;
        if (observer != null)
            observer.CollectionChanged += OnSelectedItemsChanged;
    }

    private void OnSelectedItemsChanged(object? sender, NotifyCollectionChangedEventArgs args) => RefreshSelection();

    private void RefreshSelection()
    {
        if (_syncing)
            return;
        _syncing = true;
        try
        {
            if (SelectedItems != null)
            {
                foreach (var container in _realized.Keys.ToArray())
                    ApplyModelSelection(container);
            }
            else if (!CanSelectMultipleItems)
            {
                bool selected = false;
                foreach (var container in _realized.Keys.ToArray())
                {
                    if (!_realized.ContainsKey(container))
                        continue;
                    if (container.IsSelected && selected)
                        container.IsSelected = false;
                    selected |= container.IsSelected;
                }
            }
        }
        finally
        {
            _syncing = false;
            PublishSelectedConnection();
        }
    }

    private void PublishSelectedConnection()
    {
        if (Editor is not { } editor)
            return;
        foreach (var (container, item) in _realized)
            if (container.IsSelected)
            {
                editor.UpdateSelectedConnection(item);
                return;
            }
        editor.UpdateSelectedConnection(null);
    }
}

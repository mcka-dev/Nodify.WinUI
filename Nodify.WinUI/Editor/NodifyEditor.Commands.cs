using System;
using Microsoft.UI.Xaml;
using Windows.Foundation.Collections;

namespace Nodify;

public partial class NodifyEditor
{
    private EditorCommands? _commands;

    /// <summary>Gets the commands bound to this editor instance.</summary>
    public EditorCommands Commands => _commands ??= new EditorCommands(this);

    private void InitializeCommands()
    {
        RegisterPropertyChangedCallback(ViewportZoomProperty, OnCommandPropertyChanged);
        RegisterPropertyChangedCallback(MinViewportZoomProperty, OnCommandPropertyChanged);
        RegisterPropertyChangedCallback(MaxViewportZoomProperty, OnCommandPropertyChanged);
        RegisterPropertyChangedCallback(DisablePanningProperty, OnCommandPropertyChanged);
        RegisterPropertyChangedCallback(IsSelectingProperty, OnCommandPropertyChanged);
        RegisterPropertyChangedCallback(CanSelectMultipleItemsProperty, OnCommandPropertyChanged);
        Loaded += (_, _) =>
        {
            Items.VectorChanged += OnCommandItemsChanged;
            RefreshCommandAvailability();
        };
        Unloaded += (_, _) => Items.VectorChanged -= OnCommandItemsChanged;
    }

    private void OnCommandPropertyChanged(DependencyObject sender, DependencyProperty property) => RefreshCommandAvailability();
    private void OnCommandItemsChanged(IObservableVector<object> sender, IVectorChangedEventArgs args) => RefreshCommandAvailability();
    internal void RefreshCommandAvailability() => _commands?.Refresh();

    /// <summary>Selects all selectable items when multiple selection is enabled.</summary>
    public void SelectAll()
    {
        if (!CanSelectMultipleItems)
            throw new NotSupportedException("Multiple node selection is disabled.");
        if (IsSelecting)
            return;
        foreach (var (container, model) in SnapshotContainers())
            if (OwnsContainer(container, model) && container.IsSelectable)
                container.IsSelected = true;
    }

    public void SelectAllConnections() => ConnectionsHost?.SelectAll();

    public void LockSelection()
    {
        foreach (var container in SelectedContainers)
            container.IsDraggable = false;
    }

    public void UnlockSelection()
    {
        foreach (var container in SelectedContainers)
            container.IsDraggable = true;
    }
}

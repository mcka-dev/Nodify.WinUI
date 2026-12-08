using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using DispatcherQueuePriority = Microsoft.UI.Dispatching.DispatcherQueuePriority;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Data;
using Nodify;
using Nodify.Events;
using Nodify.Interactivity;
using Windows.Foundation;
using Windows.System;
using Windows.UI.Core;
using ItemContainer = Nodify.ItemContainer;

namespace ScenarioConsumer.WinUI;

public sealed partial class ScenarioNodifyEditor : NodifyEditor
{
    private const double MinimumDetailZoom = 0.2;
    private readonly ObservableCollection<ScenarioCard> _selection = new();
    private readonly InputGesture? _cuttingGesture;
    private bool _overviewEnabled;
    private Rect _detailArea = Rect.Empty;
    public static readonly DependencyProperty IsCuttingEnabledProperty = DependencyProperty.Register(
        nameof(IsCuttingEnabled), typeof(bool), typeof(ScenarioNodifyEditor),
        new PropertyMetadata(true, OnCuttingEnabledChanged));

    public static readonly DependencyProperty IsOverviewCardProperty = DependencyProperty.RegisterAttached(
        "IsOverviewCard", typeof(bool), typeof(ScenarioNodifyEditor), new PropertyMetadata(false));

    public ScenarioNodifyEditor()
    {
        var gestures = new EditorGestures();
        _cuttingGesture = gestures.Editor.Cutting.Value;
        gestures.Editor.Selection.Invert.Unbind();
        var controlPan = new MouseGesture(PointerUpdateKind.LeftButtonPressed, VirtualKeyModifiers.Control, ignoreModifierKeysOnRelease: true);
        gestures.Editor.Pan.Value = gestures.Editor.Pan.Value is { } pan ? new AnyGesture(pan, controlPan) : controlPan;
        InputGestures = gestures;

        SelectedItems = _selection;
        FitSelectionCommand = new RelayCommand(FitSelection,
            () => SelectedCard != null && !DisablePanning);
        _selection.CollectionChanged += (_, _) => FitSelectionCommand.NotifyCanExecuteChanged();
        RegisterPropertyChangedCallback(DisablePanningProperty, (_, _) =>
        {
            FitSelectionCommand.NotifyCanExecuteChanged();
            if (!DisablePanning && FitAfterAnimation)
            {
                FitAfterAnimation = false;
                DeferredFitRequested?.Invoke();
            }
        });
        ItemContainer.AddLocationChangedHandler(this, OnCardMoved);
        Loaded += (_, _) => ScheduleCardUpdate();
        ViewportUpdated += (_, _) =>
        {
            if (_overviewEnabled && NeedsCardUpdate())
                ScheduleCardUpdate();
        };
    }

    protected override double ViewportZoomLowerBound => ScenarioCases.ScenarioMinimumZoom;

    public IRelayCommand FitSelectionCommand { get; }
    public ScenarioCard? SelectedCard => _selection.Count == 0 ? null : _selection[0];
    internal bool UpdatePending { get; private set; }
    internal bool FitAfterAnimation { get; set; }
    internal event Action? ViewCaptured;
    internal event Action? DeferredFitRequested;

    public bool IsCuttingEnabled
    {
        get => (bool)GetValue(IsCuttingEnabledProperty);
        set => SetValue(IsCuttingEnabledProperty, value);
    }

    private static void OnCuttingEnabledChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var editor = (ScenarioNodifyEditor)sender;
        if (args.NewValue is true)
        {
            editor.ActualGestures.Editor.Cutting.Value = editor._cuttingGesture;
            return;
        }

        editor.ActualGestures.Editor.Cutting.Unbind();
        if (editor.IsCutting)
        {
            editor.CancelCutting();
            editor.ReleasePointerCaptures();
        }
    }

    public static bool GetIsOverviewCard(DependencyObject card) => card.GetValue(IsOverviewCardProperty) is true;

    public static void SetIsOverviewCard(DependencyObject card, bool value) => card.SetValue(IsOverviewCardProperty, value);

    protected override void OnItemsChanged(object e)
    {
        base.OnItemsChanged(e);
        bool enabled = Items.Count >= ScenarioCases.Threshold;
        if (_overviewEnabled != enabled)
        {
            _overviewEnabled = enabled;
            ScheduleCardUpdate();
        }
    }

    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        if (element is ItemContainer card && item is ScenarioCard model)
        {
            card.Width = ScenarioCases.CardWidth;
            card.Height = ScenarioCases.CardHeight;
            card.SetBinding(ItemContainer.LocationProperty, new Binding
            {
                Source = model,
                Path = new PropertyPath(nameof(ScenarioCard.Location)),
                Mode = BindingMode.TwoWay
            });
            UpdateCard(card, model.Location, Items.Count >= ScenarioCases.Threshold);
        }
    }

    protected override void ClearContainerForItemOverride(DependencyObject element, object item)
    {
        if (element is ItemContainer card && item is ScenarioCard)
            card.ClearValue(ItemContainer.LocationProperty);
        base.ClearContainerForItemOverride(element, item);
    }

    private void OnCardMoved(object? sender, LocationChangedEventArgs args)
    {
        if (_overviewEnabled && args.Source is { } card)
            UpdateCard(card, card.Location, true);
    }

    private void ScheduleCardUpdate()
    {
        if (UpdatePending)
            return;

        UpdatePending = DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, () =>
        {
            UpdatePending = false;
            if (ItemsHost is not { } panel)
                return;

            _detailArea = DetailBounds();
            foreach (var child in panel.Children)
                if (child is ItemContainer card)
                    UpdateCard(card, card.Location, _overviewEnabled);
        });
    }

    private Rect DetailBounds()
    {
        var size = ViewportSize;
        if (ViewportZoom < MinimumDetailZoom || size.Width <= 0 || size.Height <= 0)
            return Rect.Empty;

        return new Rect(ViewportLocation.X - ScenarioCases.CardWidth, ViewportLocation.Y - ScenarioCases.CardHeight,
            size.Width + 2 * ScenarioCases.CardWidth, size.Height + 2 * ScenarioCases.CardHeight);
    }

    private bool NeedsCardUpdate()
    {
        if (ViewportZoom < MinimumDetailZoom)
            return !_detailArea.IsEmpty;

        var viewport = new Rect(ViewportLocation, ViewportSize);
        return _detailArea.IsEmpty || !_detailArea.Contains(new Point(viewport.Left, viewport.Top)) ||
            !_detailArea.Contains(new Point(viewport.Right, viewport.Bottom)) ||
            _detailArea.Width > 3 * (viewport.Width + ScenarioCases.CardWidth);
    }

    private void UpdateCard(ItemContainer card, Point location, bool enabled)
    {
        bool detail = !_detailArea.IsEmpty &&
            location.X <= _detailArea.Right && location.X + ScenarioCases.CardWidth >= _detailArea.Left &&
            location.Y <= _detailArea.Bottom && location.Y + ScenarioCases.CardHeight >= _detailArea.Top;
        if (GetIsOverviewCard(card) != (enabled && !detail))
            SetIsOverviewCard(card, enabled && !detail);
    }

    private void FitSelection()
    {
        if (DisablePanning || SelectedCard is not { } card || ActualWidth <= 0 || ActualHeight <= 0)
            return;

        FitToScreen(new Rect(card.Location, new Size(ScenarioCases.CardWidth, ScenarioCases.CardHeight)));
        ViewCaptured?.Invoke();
    }

    protected override void OnKeyDown(KeyRoutedEventArgs e)
    {
        var direction = e.Key switch
        {
            VirtualKey.Left => FocusNavigationDirection.Left,
            VirtualKey.Right => FocusNavigationDirection.Right,
            VirtualKey.Up => FocusNavigationDirection.Up,
            VirtualKey.Down => FocusNavigationDirection.Down,
            _ => FocusNavigationDirection.None
        };
        if (!e.Handled && direction != FocusNavigationDirection.None &&
            e.OriginalSource is ScenarioNodifyEditor or ItemContainer &&
            !IsKeyDown(VirtualKey.Control) && !IsKeyDown(VirtualKey.Shift) &&
            !IsKeyDown(VirtualKey.Menu) && !IsKeyDown(VirtualKey.Space) &&
            ReferenceEquals(ActiveNavigationLayer, KeyboardNavigationLayer) && NavigateFromSelection(direction))
        {
            e.Handled = true;
            return;
        }
        base.OnKeyDown(e);
    }

    internal bool NavigateFromSelection(FocusNavigationDirection direction)
    {
        if (ReferenceEquals(FocusManager.GetFocusedElement(XamlRoot), this) &&
            SelectedCard is { } selected && ContainerFromItem(selected) is ItemContainer start)
            start.Focus(FocusState.Programmatic);

        var previous = FocusManager.GetFocusedElement(XamlRoot);
        bool moved = MoveFocus(direction);
        if (moved && FocusManager.GetFocusedElement(XamlRoot) is ItemContainer target &&
            !ReferenceEquals(target, previous) && ReferenceEquals(ContainerFromItem(target.DataContext), target))
            Select(target);
        return moved;
    }

    protected override void OnPointerWheelChanged(PointerRoutedEventArgs e)
    {
        if (!e.Handled && e.KeyModifiers == VirtualKeyModifiers.Control && !DisableZooming &&
            (EditorState.AllowZoomingWhilePanning || !IsPanning) &&
            (EditorState.AllowZoomingWhileCutting || !IsCutting) &&
            (EditorState.AllowZoomingWhileSelecting || !IsSelecting) &&
            (EditorState.AllowZoomingWhilePushingItems || !IsPushingItems))
        {
            double delta = e.GetCurrentPoint(this).Properties.MouseWheelDelta;
            ZoomAtPosition(Math.Pow(2, delta / 360), GetLocationInsideEditor(e));
            e.Handled = true;
            return;
        }
        base.OnPointerWheelChanged(e);
    }

    private static bool IsKeyDown(VirtualKey key) =>
        (InputKeyboardSource.GetKeyStateForCurrentThread(key) & CoreVirtualKeyStates.Down) != 0;
}

using CommunityToolkit.Mvvm.Input;
using Nodify;
using System;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;

namespace ScenarioConsumer.WpfReference;

/// <summary>Exercises the WPF extension points used by the shared contract scenario.</summary>
internal sealed class ScenarioNodifyEditor : NodifyEditor
{
    private const int OverviewThreshold = ScenarioCases.Threshold;
    private const double MinimumDetailZoom = 0.2;

    public static readonly DependencyProperty IsCuttingEnabledProperty = DependencyProperty.Register(
        nameof(IsCuttingEnabled), typeof(bool), typeof(ScenarioNodifyEditor), new PropertyMetadata(true, OnCuttingEnabledChanged));

    public bool IsCuttingEnabled
    {
        get => (bool)GetValue(IsCuttingEnabledProperty);
        set => SetValue(IsCuttingEnabledProperty, value);
    }

    public static readonly DependencyProperty IsOverviewCardProperty = DependencyProperty.RegisterAttached(
        "IsOverviewCard", typeof(bool), typeof(ScenarioNodifyEditor), new PropertyMetadata(false));

    public static bool GetIsOverviewCard(ItemContainer card) => (bool)card.GetValue(IsOverviewCardProperty);
    public static void SetIsOverviewCard(ItemContainer card, bool value) => card.SetValue(IsOverviewCardProperty, value);

    private bool _useOverview;
    private bool _updatePending;
    private Rect _detailArea = Rect.Empty;

    public ScenarioNodifyEditor()
    {
        InputGestures = new ScenarioEditorGestures();
        ViewportUpdated += (_, _) =>
        {
            if (_useOverview && NeedsCardUpdate())
            {
                ScheduleCardUpdate();
            }
        };
        AddHandler(ItemContainer.LocationChangedEvent, new RoutedEventHandler(OnCardMoved));
    }

    private static void OnCuttingEnabledChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var editor = (ScenarioNodifyEditor)sender;
        bool enabled = (bool)args.NewValue;
        if (editor.InputGestures is ScenarioEditorGestures gestures)
        {
            gestures.SetCuttingEnabled(enabled);
        }

        if (!enabled && editor.IsCutting)
        {
            editor.CancelCutting();
            if (editor.IsMouseCaptured)
            {
                editor.ReleaseMouseCapture();
            }
        }
    }

    protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
    {
        bool large = Items.Count >= OverviewThreshold;
        if (large != _useOverview)
        {
            _useOverview = large;
            ScheduleCardUpdate();
        }
        base.OnItemsChanged(e);
    }

    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        if (element is ItemContainer card && item is GraphNode node)
        {
            // WPF can prepare new containers before delivering the collection reset to the editor.
            UpdateCard(card, node.Location, Items.Count >= OverviewThreshold);
        }
    }

    private void OnCardMoved(object sender, RoutedEventArgs args)
    {
        if (_useOverview && args.OriginalSource is ItemContainer card)
        {
            UpdateCard(card, card.Location, true);
        }
    }

    private void ScheduleCardUpdate()
    {
        if (_updatePending)
        {
            return;
        }

        _updatePending = true;
        Dispatcher.InvokeAsync(() =>
        {
            _updatePending = false;
            if (ItemsHost == null)
            {
                return;
            }

            _detailArea = DetailBounds();
            foreach (UIElement element in ItemsHost.Children)
            {
                if (element is ItemContainer card)
                {
                    UpdateCard(card, card.Location, _useOverview);
                }
            }
        }, DispatcherPriority.Render);
    }

    private Rect DetailBounds()
    {
        // At overview scale even the card heading is only a few pixels high.
        if (ViewportZoom < MinimumDetailZoom || ViewportSize.IsEmpty)
        {
            return Rect.Empty;
        }

        var bounds = new Rect(ViewportLocation, ViewportSize);
        bounds.Inflate(GraphNode.Width, GraphNode.Height);
        return bounds;
    }

    private bool NeedsCardUpdate()
    {
        if (ViewportZoom < MinimumDetailZoom)
        {
            return !_detailArea.IsEmpty;
        }

        var viewport = new Rect(ViewportLocation, ViewportSize);
        return !_detailArea.Contains(viewport) || _detailArea.Width > 3 * (viewport.Width + GraphNode.Width);
    }

    private void UpdateCard(ItemContainer card, Point location, bool large)
    {
        bool overview = large && !IsInDetailArea(location);
        if (overview != GetIsOverviewCard(card))
        {
            SetIsOverviewCard(card, overview);
        }
    }

    private bool IsInDetailArea(Point location) =>
        !_detailArea.IsEmpty && _detailArea.IntersectsWith(new Rect(location, new Size(GraphNode.Width, GraphNode.Height)));

    public IRelayCommand FitSelectionCommand => field ??= new RelayCommand(FitSelection, CanFitSelection);

    static ScenarioNodifyEditor()
    {
        SelectedItemProperty.OverrideMetadata(typeof(ScenarioNodifyEditor), new FrameworkPropertyMetadata(OnFitSelectionStateChanged));
        DisablePanningProperty.OverrideMetadata(typeof(ScenarioNodifyEditor), new FrameworkPropertyMetadata(OnFitSelectionStateChanged));
        // Nodify clamps the minimum to 10%, even when the view requests 2% for a large graph.
        MinViewportZoomProperty.OverrideMetadata(typeof(ScenarioNodifyEditor), new FrameworkPropertyMetadata
        {
            CoerceValueCallback = (_, value) => Math.Max(ScenarioCases.ScenarioMinimumZoom, (double)value)
        });
    }

    private static void OnFitSelectionStateChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var editor = (ScenarioNodifyEditor)sender;
        editor.FitSelectionCommand.NotifyCanExecuteChanged();
        if (args.Property == DisablePanningProperty && args.NewValue is false && editor.FitAfterAnimation)
        {
            editor.FitAfterAnimation = false;
            editor.DeferredFitRequested?.Invoke();
        }
    }

    internal bool FitAfterAnimation { get; set; }
    internal event Action? ViewCaptured;
    internal event Action? DeferredFitRequested;

    private bool CanFitSelection() => SelectedItem is GraphNode && !DisablePanning;

    private void FitSelection()
    {
        if (DisablePanning || SelectedItem is not GraphNode node || ActualWidth <= 0 || ActualHeight <= 0)
        {
            return;
        }

        FitToScreen(new Rect(node.Location, new Size(GraphNode.Width, GraphNode.Height)));
        ViewCaptured?.Invoke();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key is not (Key.Up or Key.Down or Key.Left or Key.Right) || e.KeyboardDevice.Modifiers != ModifierKeys.None ||
            e.KeyboardDevice.IsKeyDown(Key.Space) || ActiveNavigationLayer != KeyboardNavigationLayer ||
            (e.OriginalSource != this && e.OriginalSource is not ItemContainer))
        {
            base.OnKeyDown(e);
            return;
        }

        // A canvas click leaves keyboard focus on the editor. Start the native traversal at the selected card.
        if (IsKeyboardFocused && SelectedItem is GraphNode selected &&
            ItemContainerGenerator.ContainerFromItem(selected) is ItemContainer start)
        {
            start.Focus();
        }

        var previous = Keyboard.FocusedElement;
        base.OnKeyDown(e);
        if (e.Handled && Keyboard.FocusedElement is ItemContainer target && target != previous && target.Editor == this)
        {
            Select(target);
        }
    }

    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        if (Keyboard.Modifiers != ModifierKeys.Control || InputGestures is not { } gestures)
        {
            base.OnMouseWheel(e);
            return;
        }

        var previous = gestures.Editor.ZoomModifierKey;
        gestures.Editor.ZoomModifierKey = ModifierKeys.Control;
        try
        {
            base.OnMouseWheel(e);
        }
        finally
        {
            gestures.Editor.ZoomModifierKey = previous;
        }
    }
}

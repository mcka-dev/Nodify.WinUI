using System.Collections.ObjectModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;
using Nodify.Workflow.Designer;
using R3;

namespace Nodify.Workflow.WinUI;

public sealed class WorkflowEditor : NodifyEditor
{
    private readonly ObservableCollection<WorkflowStepViewModel> _selection = [];
    private IDisposable? _selectedStepSubscription;
    private long _viewportSizeToken;
    private bool _syncingSelection;
    internal WorkflowDesignerViewModel? Workflow { get; private set; }

    public WorkflowEditor()
    {
        SelectedItems = _selection;
        _selection.CollectionChanged += (_, _) =>
        {
            if (!_syncingSelection && Workflow is { } workflow)
                workflow.SelectedStep.Value = _selection.LastOrDefault();
        };
        Unloaded += (_, _) => Detach();
    }

    internal void Attach(WorkflowDesignerViewModel workflow)
    {
        Workflow = workflow;
        InputGestures = workflow.EditorGestures;
        ItemsSource = workflow.StepItems;
        Connections = workflow.ConnectionItems;
        Bind(this, ViewportLocationProperty, workflow.ViewportPosition);
        Bind(this, ViewportZoomProperty, workflow.ViewportZoom);
        _selectedStepSubscription = workflow.SelectedStep.Subscribe(SelectStep);
        _viewportSizeToken = RegisterPropertyChangedCallback(ViewportSizeProperty, (_, _) =>
        {
            if (ViewportSize.Width > 0 && ViewportSize.Height > 0)
                workflow.ViewportSize.Value = ViewportSize;
        });
    }

    private void Detach()
    {
        if (Workflow == null)
            return;

        Workflow = null;
        _selectedStepSubscription?.Dispose();
        _selectedStepSubscription = null;
        UnregisterPropertyChangedCallback(ViewportSizeProperty, _viewportSizeToken);
        ClearValue(ViewportLocationProperty);
        ClearValue(ViewportZoomProperty);
        ItemsSource = null;
        Connections = null;
        _selection.Clear();
    }

    private void SelectStep(WorkflowStepViewModel? step)
    {
        if (step == _selection.LastOrDefault())
            return;
        _syncingSelection = true;
        try
        {
            _selection.Clear();
            if (step != null)
                _selection.Add(step);
        }
        finally
        {
            _syncingSelection = false;
        }
    }

    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        if (element is ItemContainer container && item is WorkflowStepViewModel step)
        {
            Bind(container, ItemContainer.LocationProperty, step.Position);
            container.SizeChanged += OnContainerSizeChanged;
        }
    }

    protected override void ClearContainerForItemOverride(DependencyObject element, object item)
    {
        if (element is ItemContainer container)
        {
            container.SizeChanged -= OnContainerSizeChanged;
            container.ClearValue(ItemContainer.LocationProperty);
        }
        base.ClearContainerForItemOverride(element, item);
    }

    private static void OnContainerSizeChanged(object sender, SizeChangedEventArgs args)
    {
        if (sender is ItemContainer { DataContext: WorkflowStepViewModel step })
            step.Size.Value = args.NewSize;
    }

    private static void Bind(FrameworkElement element, DependencyProperty property, object source) =>
        element.SetBinding(property, new Binding
        {
            Source = source,
            Path = new PropertyPath("Value"),
            Mode = BindingMode.TwoWay
        });
}

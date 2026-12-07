using FluentIcons.Common;
using Nodify.Interactivity;
using Nodify.Workflow.Common;
using ObservableCollections;
using R3;

namespace Nodify.Workflow.Designer;

internal abstract class WorkflowDesignerViewModel : IDisposable
{
    public BindableReactiveProperty<string> Name { get; }
    public ClampedViewportProperty ViewportPosition { get; }
    public BindableReactiveProperty<Size> ViewportSize { get; } = new();
    public BindableReactiveProperty<double> ViewportZoom { get; } = new(1d);

    public ObservableList<WorkflowStepViewModel> Steps { get; } = [];
    public ObservableList<WorkflowStepConnectionViewModel> Connections { get; } = [];
    public NotifyCollectionChangedSynchronizedViewList<WorkflowStepViewModel> StepItems { get; }
    public NotifyCollectionChangedSynchronizedViewList<WorkflowStepConnectionViewModel> ConnectionItems { get; }

    public BindableReactiveProperty<WorkflowStepViewModel?> SelectedStep { get; } = new(null);

    public EditorGestures EditorGestures { get; } = new();
    protected CompositeDisposable Subscriptions { get; } = new();
    private bool _initialized;

    public WorkflowDesignerViewModel()
    {
        Name = new BindableReactiveProperty<string>(string.Empty);
        ViewportPosition = new ClampedViewportProperty(Steps, ViewportSize);
        StepItems = Steps.ToWritableNotifyCollectionChanged();
        ConnectionItems = Connections.ToWritableNotifyCollectionChanged();

        ConfigureDefaultGestures();
    }

    public virtual void OnPostInitialize()
    {
        if (_initialized)
            return;
        _initialized = true;
        ViewportPosition.ObserveStepChanges();
        Subscriptions.Add(Steps.ObserveRemove().Subscribe(change =>
        {
            var step = change.Value;
            if (Steps.Contains(step))
                return;
            for (int i = Connections.Count - 1; i >= 0; i--)
                if (ReferenceEquals(Connections[i].From, step) || ReferenceEquals(Connections[i].To, step))
                    Connections.RemoveAt(i);
            if (ReferenceEquals(SelectedStep.Value, step))
                SelectedStep.Value = null;
        }));
        Subscriptions.Add(Steps.ObserveClear().Subscribe(_ =>
        {
            Connections.Clear();
            SelectedStep.Value = null;
        }));
    }

    public void Dispose()
    {
        Subscriptions.Dispose();
        ViewportPosition.StopObserving();
        StepItems.Dispose();
        ConnectionItems.Dispose();
    }

    protected virtual void ConfigureDefaultGestures()
    {
        EditorGestures.Editor.PanWithMouseWheel = true;
        EditorGestures.Editor.ZoomModifierKey = ModifierKeys.Control;
    }
}

internal sealed class MainWorkflowDesignerViewModel : WorkflowDesignerViewModel
{

    protected override void ConfigureDefaultGestures()
    {
        base.ConfigureDefaultGestures();

        EditorGestures.LockEditing();
    }
}

internal sealed class SubWorkflowDesignerViewModel : WorkflowDesignerViewModel
{
    private readonly EditorGestures _backupGestures = new();

    public ToggleCommandViewModel LockViewCommand { get; }
    public INodifyCommand RemoveStepCommand { get; }

    public SubWorkflowDesignerViewModel()
    {
        LockViewCommand = new ToggleCommandViewModel(new ReactiveCommand())
        {
            Icon = { Value = Icon.LockOpen },
            IconChecked = { Value = Icon.LockClosed },
        };
        RemoveStepCommand = new DelegateCommand(() =>
        {
            if (!LockViewCommand.IsChecked.Value && SelectedStep.Value is { } step)
                Steps.Remove(step);
        }, () => !LockViewCommand.IsChecked.Value && SelectedStep.Value != null);
        Subscriptions.Add(SelectedStep.Skip(1).Subscribe(_ => RemoveStepCommand.RaiseCanExecuteChanged()));

        Subscriptions.Add(LockViewCommand.IsChecked.Skip(1).Subscribe(value =>
        {
            if (value)
            {
                LockViewCommand.ToolTip.Value = "Unlock editing";

                _backupGestures.Apply(EditorGestures);
                EditorGestures.LockEditing();
            }
            else
            {
                LockViewCommand.ToolTip.Value = "Lock editing";

                EditorGestures.Apply(_backupGestures);
            }
            RemoveStepCommand.RaiseCanExecuteChanged();
        }));
        LockViewCommand.ToolTip.Value = "Lock editing";
        ViewportPosition.EdgePadding = 200;

        ConfigureDefaultGestures();
    }

    protected override void ConfigureDefaultGestures()
    {
        base.ConfigureDefaultGestures();

        EditorGestures.Editor.PanVerticalModifierKey = ModifierKeys.Shift;
        EditorGestures.Editor.PanHorizontalModifierKey = ModifierKeys.None;

        _backupGestures.Apply(EditorGestures);
    }
}

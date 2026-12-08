using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Nodify.Workflow.Designer;
using Nodify.Workflow.Settings;
using Nodify.Workflow.Shell;
using R3;

namespace Nodify.Workflow.WinUI;

public sealed partial class WorkflowWorkspace : UserControl, IDisposable
{
    private readonly CompositeDisposable _subscriptions = new();
    private WeakReference<Control>? _graphFocus;
    private bool _disposed;
    internal ApplicationViewModel Model { get; } = new();
    internal WorkflowEditor? GraphEditor => ((ChildHost.Content ?? RootHost.Content) as WorkflowCanvas)?.Graph;
    internal ContentDialog? ActiveSettingsDialog { get; private set; }

    public WorkflowWorkspace()
    {
        InitializeComponent();
        DataContext = Model;
        RootHost.Content = new WorkflowCanvas(Model.MainWorkflow.Value);
        _subscriptions.Add(Model.Navigation.CurrentView.Subscribe(ShowWorkflow));
        _subscriptions.Add(Model.IsZenMode.Subscribe(UpdatePanels));
        Model.SettingsRequested += ShowSettings;
    }

    private void ShowWorkflow(object? current)
    {
        if (GraphEditor is { } previous)
            previous.GotFocus -= RememberFocus;
        _graphFocus = null;
        ChildHost.Content = current is SubWorkflowDesignerViewModel child ? new WorkflowCanvas(child) : null;
        if (GraphEditor is { } editor)
            editor.GotFocus += RememberFocus;
        UpdatePanels(Model.IsZenMode.Value);
    }

    private void UpdatePanels(bool zen)
    {
        bool nested = ChildHost.Content != null;
        Sidebar.Visibility = zen ? Visibility.Collapsed : Visibility.Visible;
        ChildColumn.Width = nested ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
        RootColumn.Width = nested ? new GridLength(zen ? 0 : 350) : new GridLength(1, GridUnitType.Star);
        RootHost.Visibility = nested && zen ? Visibility.Collapsed : Visibility.Visible;
    }

    private void RememberFocus(object sender, RoutedEventArgs args)
    {
        if (args.OriginalSource is Control focus)
            _graphFocus = new(focus);
    }

    private async void ShowSettings()
    {
        if (ActiveSettingsDialog != null || XamlRoot == null)
            return;
        var workflow = Model.SelectedWorkflow.Value;
        if (workflow == null)
            return;

        var editor = GraphEditor;
        var focused = FocusManager.GetFocusedElement(XamlRoot) as Control;
        Control? focus = null;
        for (DependencyObject? element = focused; element != null; element = VisualTreeHelper.GetParent(element))
        {
            if (ReferenceEquals(element, editor))
            {
                focus = focused;
                break;
            }
        }
        if (focus == null)
            _graphFocus?.TryGetTarget(out focus);
        if (focus == null && workflow.SelectedStep.Value is { } step)
            focus = editor?.ContainerFromItem(step) as Control;
        using var settings = new ApplicationSettingsViewModel(workflow.EditorGestures);
        var dialog = new ContentDialog
        {
            XamlRoot = XamlRoot,
            Title = "Workflow settings",
            CloseButtonText = "Done",
            Content = new WorkflowSettingsView(settings)
        };
        ActiveSettingsDialog = dialog;
        try
        {
            await dialog.ShowAsync();
        }
        finally
        {
            if (!DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, () =>
            {
                if (!_disposed && (focus is not { IsLoaded: true } || !focus.Focus(FocusState.Programmatic)))
                    GraphEditor?.Focus(FocusState.Programmatic);
                ActiveSettingsDialog = null;
            }))
                ActiveSettingsDialog = null;
        }
    }

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;
        ActiveSettingsDialog?.Hide();
        Model.SettingsRequested -= ShowSettings;
        _subscriptions.Dispose();
        if (GraphEditor is { } editor)
            editor.GotFocus -= RememberFocus;
        ChildHost.Content = null;
        RootHost.Content = null;
        Model.Dispose();
    }
}

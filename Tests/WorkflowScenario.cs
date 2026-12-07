using Nodify.Workflow.Designer;
using Nodify.Workflow.Shell;
using Nodify.Workflow.Settings;
using System.Runtime.CompilerServices;
using ObservableCollections;
using R3;

namespace Nodify.ContractTests;

internal static class WorkflowScenario
{
    internal static void VerifyPath(ApplicationViewModel model, bool nested)
    {
        string[] labels = nested ? ["Release pipeline", "Run tests"] : ["Release pipeline"];
        Require(model.Breadcrumbs.Breadcrumbs.Select(crumb => crumb.RouteKey).SequenceEqual(labels), "Wrong workflow breadcrumbs.");
        Require(model.Navigation.Stack.Count == labels.Length && model.Navigation.CanNavigateBack.Value == nested, "Wrong workflow history.");
        Require(ReferenceEquals(model.Navigation.CurrentView.Value, nested ? model.Workflows[0] : (object)model.MainWorkflow.Value),
            "The workflow view model was recreated or the wrong route was opened.");
    }

    internal static KeyGestureSelectorViewModel OpenEditorShortcuts(ApplicationSettingsViewModel settings)
    {
        var categories = (KeybindingsSettingsViewModel)settings.NavigationService.CurrentView.Value!;
        categories.Categories.Single(category => category.Name.Value == "Editor").SelectCommand.Execute(Unit.Default);
        Require(settings.Breadcrumbs.Breadcrumbs.Select(crumb => crumb.RouteKey).SequenceEqual(new[] { "Keybindings", "Editor" }),
            "Wrong settings breadcrumbs.");
        var editor = (EditorKeybindingsListViewModel)settings.NavigationService.CurrentView.Value!;
        return (KeyGestureSelectorViewModel)editor.Keybindings.SelectMany(group => group)
            .Single(binding => binding.Label.Value == "Reset viewport").GestureEditor;
    }

    internal static void VerifyRemoval(SubWorkflowDesignerViewModel workflow, WorkflowStepViewModel removed)
    {
        Require(workflow.SelectedStep.Value == null && !workflow.Steps.Contains(removed) && !workflow.StepItems.Contains(removed),
            "Removing a step must clear the selection and remove its presented item.");
        Require(workflow.Connections.All(edge => edge.From != removed && edge.To != removed), "A removed step retained an incident edge.");
    }

    internal static void VerifyViewportObserverReleased()
    {
        var retainedStep = new WorkflowStepViewModel("Removed");
        var observer = DetachStep(retainedStep);
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        Require(!observer.IsAlive, "The removed step still retains its viewport observer.");
        GC.KeepAlive(retainedStep);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference DetachStep(WorkflowStepViewModel step)
    {
        var steps = new ObservableList<WorkflowStepViewModel> { step };
        var size = new BindableReactiveProperty<Size>();
        var viewport = new ClampedViewportProperty(steps, size);
        viewport.ObserveStepChanges();
        steps.Remove(step);
        return new WeakReference(viewport);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}

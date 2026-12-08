using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Nodify;
using Nodify.ContractTests;
using Nodify.Interactivity;
using Nodify.Workflow.Settings;
using Nodify.Workflow.WinUI;
using Windows.Foundation;
using Windows.System;
using Windows.Win32.UI.Input.KeyboardAndMouse;
using Container = Nodify.ItemContainer;

namespace ContractClient;

public sealed partial class ContractView
{
    internal static async Task VerifyWorkflowAsync(Window window, WorkflowWorkspace workspace, bool nativeInput)
    {
        var app = workspace.Model;
        var root = app.MainWorkflow.Value;
        var nested = app.Workflows[0];
        await WaitForAsync(() => workspace.GraphEditor is { IsLoaded: true, ActualWidth: > 0 } editor &&
            editor.ContainerFromItem(root.Steps[0]) is Container { IsLoaded: true }, "Workflow root canvas");
        WorkflowScenario.VerifyPath(app, nested: false);
        var rootEditor = workspace.GraphEditor!;
        rootEditor.ViewportZoom = 0.9;
        rootEditor.ViewportLocation = new Point(32, 90);
        var rootLocation = rootEditor.ViewportLocation;
        await WaitForAsync(() => root.ViewportZoom.Value == 0.9 && root.ViewportPosition.Value == rootLocation, "Root viewport binding");
        await Click(FindButton(rootEditor, "Run tests"), () => app.SelectedWorkflow.Value == nested);
        await WaitForAsync(() => workspace.GraphEditor is { IsLoaded: true, ActualWidth: > 0 } editor &&
            ReferenceEquals(editor.Workflow, nested) && editor.ContainerFromItem(nested.Steps[0]) is Container { IsLoaded: true },
            "Nested workflow canvas");
        WorkflowScenario.VerifyPath(app, nested: true);
        Require(rootEditor.IsLoaded && rootEditor.ActualWidth > 0 && ReferenceEquals(rootEditor.Workflow, root),
            "The main workflow must remain visible alongside the child workflow.");
        var nestedEditor = workspace.GraphEditor!;
        nestedEditor.ViewportZoom = 1.25;
        nestedEditor.ViewportLocation = new Point(48, -150);
        var childLocation = nestedEditor.ViewportLocation;
        await WaitForAsync(() => nested.ViewportZoom.Value == 1.25 && nested.ViewportPosition.Value == childLocation,
            "Nested viewport binding");
        var breadcrumbBar = FindVisual<ItemsControl>(workspace, control => control.Name == "BreadcrumbBar");
        await WaitForAsync(() => FindVisualOrNull<Button>(breadcrumbBar, button => Equals(button.Content, "Release pipeline")) is { IsEnabled: true },
            "The root breadcrumb became actionable");
        await Click(FindButton(breadcrumbBar, "Release pipeline"), () => app.SelectedWorkflow.Value == null);
        await WaitForAsync(() => workspace.GraphEditor is { IsLoaded: true } graph && graph.ViewportZoom == 0.9 &&
            graph.ViewportLocation == rootLocation, "Restored root viewport");
        WorkflowScenario.VerifyPath(app, nested: false);

        await Click(FindButton(workspace.GraphEditor!, "Run tests"), () => app.SelectedWorkflow.Value == nested);
        await WaitForAsync(() => workspace.GraphEditor is { IsLoaded: true } graph && graph.ViewportZoom == 1.25 &&
            graph.ViewportLocation == childLocation, "Restored child viewport");
        nestedEditor = workspace.GraphEditor!;
        var step = nested.Steps[1];
        await WaitForAsync(() => nestedEditor.ContainerFromItem(step) is Container { IsLoaded: true }, "Child step to open");
        var target = (Container)nestedEditor.ContainerFromItem(step);
        nestedEditor.Select(target);
        Require(ReferenceEquals(step, nested.SelectedStep.Value), "Opening a step did not update the selected model.");
        Require(target.Focus(FocusState.Programmatic), "Could not focus the selected step.");
        await WaitForAsync(() => ReferenceEquals(FocusManager.GetFocusedElement(workspace.XamlRoot), target),
            "The selected graph step acquired focus before settings opened");
        Console.WriteLine("PASS Workflow: step, nested workflow, breadcrumbs, parent return and both saved viewports");

        var reset = nested.EditorGestures.Editor.ResetViewport;
        var oldGesture = reset.Value;
        await Click(FindButton(workspace, "Settings"), () => workspace.ActiveSettingsDialog != null);
        var dialog = workspace.ActiveSettingsDialog!;
        var settingsView = (WorkflowSettingsView)dialog.Content;
        var settings = (ApplicationSettingsViewModel)settingsView.DataContext;
        await WaitForAsync(() => FindVisualOrNull<Button>(settingsView, button => Equals(button.Content, "Editor")) is { IsLoaded: true },
            "Settings keybinding categories");
        await Click(FindButton(settingsView, "Editor"), () => settings.NavigationService.CurrentView.Value is EditorKeybindingsListViewModel);
        Require(settings.Breadcrumbs.Breadcrumbs.Select(crumb => crumb.RouteKey).SequenceEqual(new[] { "Keybindings", "Editor" }),
            "The settings breadcrumb route is wrong.");
        Require(ReferenceEquals(reset.Value, oldGesture), "Opening the settings changed the mapped gesture.");

        if (nativeInput)
        {
            var scroll = FindVisual<ScrollViewer>(settingsView, element => element.Name == "SettingsScroll");
            await WaitForAsync(() => scroll.ScrollableHeight > 0, "Editor binding groups to populate");
            scroll.ChangeView(null, scroll.ScrollableHeight, null, true);
            await WaitForAsync(() => FindShortcut() is { IsLoaded: true }, "Reset viewport shortcut editor");
            var shortcut = FindShortcut()!;
            var content = (UIElement)scroll.Content;
            var offset = shortcut.TransformToVisual(content).TransformPoint(default).Y;
            scroll.ChangeView(null, Math.Max(0, offset - 64), null, true);
            await WaitForAsync(() =>
            {
                var location = shortcut.TransformToVisual(scroll).TransformPoint(default);
                return location.Y >= 0 && location.Y + shortcut.ActualHeight <= scroll.ActualHeight;
            }, "Shortcut editor scrolled into the dialog viewport");
            await Click(shortcut, () => Equals(shortcut.Content, "Press a shortcut"));
            await NativePointer.PressKeyAsync(window, Center(workspace), VIRTUAL_KEY.VK_F9, null,
                () => reset.Value is KeyGesture { Key: VirtualKey.F9 }, "Recording F9 in the Workflow settings");
        }
        else
        {
            var page = (EditorKeybindingsListViewModel)settings.NavigationService.CurrentView.Value!;
            var binding = (KeyGestureSelectorViewModel)page.Keybindings.SelectMany(group => group)
                .Single(item => item.Label.Value == "Reset viewport").GestureEditor;
            binding.SetShortcut(VirtualKey.F9, VirtualKeyModifiers.None);
        }

        await WaitForAsync(() => FindVisualOrNull<Button>(settingsView, button => Equals(button.Content, "Keybindings")) is { IsLoaded: true },
            "The Keybindings breadcrumb in the settings window");
        await Click(FindButton(settingsView, "Keybindings"), () => settings.Breadcrumbs.Breadcrumbs.Count == 1);
        if (nativeInput)
            await Click(FindButton(dialog, "Done"), () => workspace.ActiveSettingsDialog == null);
        else
            dialog.Hide();
        await WaitForAsync(() => workspace.ActiveSettingsDialog == null &&
            ReferenceEquals(FocusManager.GetFocusedElement(workspace.XamlRoot), target), "Focus restored to the selected graph step");
        Require(reset.Value is KeyGesture { Key: VirtualKey.F9 } &&
            root.EditorGestures.Editor.ResetViewport.Value is KeyGesture { Key: VirtualKey.Home },
            "The shortcut must change only for the current workflow.");
        if (nativeInput)
        {
            await NativePointer.PressKeyAsync(window, Center(nestedEditor), VIRTUAL_KEY.VK_HOME, null, () => true, "Old gesture");
            await Task.Delay(100);
            Require(nestedEditor.ViewportZoom == 1.25, "Home is still bound in the nested workflow.");
            await NativePointer.PressKeyAsync(window, Center(nestedEditor), VIRTUAL_KEY.VK_F9, null,
                () => nestedEditor.ViewportZoom == 1, "The remapped gesture resets the current workflow viewport");
        }
        Console.WriteLine("PASS Workflow: settings breadcrumbs, isolated remapping, dialog close and focus restoration");

        var activeCanvas = FindVisual<WorkflowCanvas>(workspace, canvas => ReferenceEquals(canvas.Graph, nestedEditor));
        await Click(FindButton(activeCanvas, "Remove step"), () => !nested.Steps.Contains(step));
        WorkflowScenario.VerifyRemoval(nested, step);
        await WaitForAsync(() => nestedEditor.ContainerFromItem(step) == null, "Removed step presenter");
        step.Position.Value = new Point(10000, 10000);
        nested.ViewportPosition.Value = new Point(10000, 10000);
        Require(nested.ViewportPosition.Value.X < 2000, "A removed step changed the viewport bounds.");
        WorkflowScenario.VerifyViewportObserverReleased();
        await Click(FindButton(workspace, "Back"), () => app.SelectedWorkflow.Value == null);
        WorkflowScenario.VerifyPath(app, nested: false);
        Console.WriteLine("PASS Workflow: removal, edge cleanup, visual detach and released step subscription");
        return;

        ShortcutButton? FindShortcut() => FindVisualOrNull<ShortcutButton>(settingsView,
            button => button.DataContext is KeyGestureSelectorViewModel binding && ReferenceEquals(binding.GestureRef, reset));

        async Task Click(Button button, Func<bool> completed)
        {
            if (nativeInput)
            {
                await NativePointer.ClickButtonAsync(window, Center(button), button.Content?.ToString() ?? button.Name, completed);
                return;
            }
            ((IInvokeProvider)new ButtonAutomationPeer(button).GetPattern(PatternInterface.Invoke)).Invoke();
            await WaitForAsync(completed, $"Workflow button {button.Content}");
        }

        static Button FindButton(DependencyObject parent, string label) =>
            FindVisualOrNull<Button>(parent, button => Equals(button.Content, label)) ??
                throw new InvalidOperationException($"Missing '{label}' button in {parent.GetType().Name}.");

        System.Drawing.Point Center(FrameworkElement element) =>
            NativePointer.ToScreen(window, element, new Point(element.ActualWidth / 2, element.ActualHeight / 2));
    }
}

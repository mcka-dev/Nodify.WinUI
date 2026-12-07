using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Nodify.ContractTests;
using Nodify.Interactivity;
using Nodify.Workflow.Designer;
using Nodify.Workflow.Settings;
using Nodify.Workflow.Shell;
using Nodify.Workflow;
using Xunit;

namespace Nodify.Wpf.ContractTests;

#pragma warning disable WPF0001 // Use the same theme as the standalone WPF Workflow window.
[Collection<WpfApplicationCollection>]
public sealed class WorkflowContractTests(WpfApplicationFixture application)
{
    [Fact]
    public Task RemovedStepDoesNotKeepViewportObserverAlive() => application.Run(WorkflowScenario.VerifyViewportObserverReleased);

    [Fact]
    public Task MainAndNestedWorkflowRestoreViewportShortcutAndFocus() => application.RunAsync(async () =>
    {
        var app = Application.Current;
        var previousTheme = app.ThemeMode;
        var autoRegister = NodifyEditor.AutoRegisterConnectionsLayer;
        var resources = new ResourceDictionary
        {
            MergedDictionaries =
            {
                new ResourceDictionary { Source = new Uri("/Nodify.Workflow;component/Common/ControlStyles.xaml", UriKind.Relative) },
                new ResourceDictionary { Source = new Uri("/Nodify.Workflow;component/Common/CommonDataTemplates.xaml", UriKind.Relative) }
            }
        };
        MainWindow? window = null;
        try
        {
            app.ThemeMode = ThemeMode.Dark;
            app.Resources.MergedDictionaries.Add(resources);
            window = new MainWindow();
            window.Show();
            window.Activate();
            var model = (ApplicationViewModel)window.DataContext;
            var root = model.MainWorkflow.Value;
            var nested = model.Workflows[0];
            await WaitFor(() => EditorFor(root, window) != null);
            WorkflowScenario.VerifyPath(model, nested: false);
            var rootEditor = EditorFor(root, window)!;
            rootEditor.ViewportZoom = 0.9;
            var rootLocation = rootEditor.ViewportLocation;

            var open = Descendants(rootEditor).OfType<Button>().Single(button => Equals(button.Content, "Run tests"));
            open.Command.Execute(open.CommandParameter);
            await WaitFor(() => EditorFor(nested, window) is { IsLoaded: true, ActualWidth: > 0 });
            WorkflowScenario.VerifyPath(model, nested: true);
            var editor = EditorFor(nested, window)!;
            editor.ViewportZoom = 1.25;
            editor.ViewportLocation = new Point(48, -150);
            var childLocation = editor.ViewportLocation;
            await WaitFor(() => nested.ViewportPosition.Value == childLocation && nested.ViewportZoom.Value == 1.25);
            ((ICommand)model.Breadcrumbs.Breadcrumbs[0].Command!).Execute(null);
            WorkflowScenario.VerifyPath(model, nested: false);
            Assert.Equal(0.9, rootEditor.ViewportZoom);
            Assert.Equal(rootLocation, rootEditor.ViewportLocation);

            model.OpenWorkflow(nested);
            await WaitFor(() => EditorFor(nested, window) is { IsLoaded: true } child && child.ViewportZoom == 1.25 &&
                child.ViewportLocation == childLocation);
            editor = EditorFor(nested, window)!;
            var step = nested.Steps[1];
            editor.SelectedItem = step;
            Assert.Same(step, nested.SelectedStep.Value);
            Assert.True(editor.Focus());
            var focus = Keyboard.FocusedElement;
            Assert.NotNull(focus);
            var reset = nested.EditorGestures.Editor.ResetViewport;
            var originalGesture = reset.Value;
            var modal = window.Dispatcher.InvokeAsync(async () =>
            {
                await WaitFor(() => window.OwnedWindows.OfType<ApplicationSettingsWindow>().Any(candidate => candidate.IsLoaded));
                var dialog = window.OwnedWindows.OfType<ApplicationSettingsWindow>().Single();
                try
                {
                    var settings = (ApplicationSettingsViewModel)dialog.DataContext;
                    var selector = WorkflowScenario.OpenEditorShortcuts(settings);
                    Assert.Same(originalGesture, reset.Value);
                    selector.SetShortcut(Key.F9, ModifierKeys.None);
                    ((ICommand)settings.Breadcrumbs.Breadcrumbs[0].Command!).Execute(null);
                    Assert.Single(settings.Breadcrumbs.Breadcrumbs);
                }
                finally
                {
                    dialog.Close();
                }
            }, DispatcherPriority.Background);
            ((ICommand)model.OpenSettingsCommand.Command).Execute(null);
            await modal.Task.Unwrap();
            await WaitFor(() => ReferenceEquals(Keyboard.FocusedElement, focus));
            Assert.Equal(Key.F9, Assert.IsType<KeyGesture>(reset.Value).Key);
            Assert.Equal(Key.Home, Assert.IsType<KeyGesture>(root.EditorGestures.Editor.ResetViewport.Value).Key);
            SendKey(editor, Key.Home);
            await Task.Delay(100);
            Assert.Equal(1.25, editor.ViewportZoom);
            SendKey(editor, Key.F9);
            await WaitFor(() => Math.Abs(editor.ViewportZoom - 1) < 0.0001);

            nested.RemoveStepCommand.Execute(null);
            WorkflowScenario.VerifyRemoval(nested, step);
            step.Position.Value = new Point(10000, 10000);
            editor.ViewportLocation = new Point(10000, 10000);
            Assert.True(editor.ViewportLocation.X < 2000);
            model.Navigation.NavigateBack();
            WorkflowScenario.VerifyPath(model, nested: false);
        }
        finally
        {
            window?.Close();
            app.Resources.MergedDictionaries.Remove(resources);
            app.ThemeMode = previousTheme;
            NodifyEditor.AutoRegisterConnectionsLayer = autoRegister;
        }
    });

    private static NodifyEditor? EditorFor(WorkflowDesignerViewModel model, DependencyObject parent) =>
        Descendants(parent).OfType<NodifyEditor>().FirstOrDefault(editor => ReferenceEquals(editor.DataContext, model));

    private static IEnumerable<DependencyObject> Descendants(DependencyObject parent)
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            yield return child;
            foreach (var descendant in Descendants(child))
                yield return descendant;
        }
    }

    private static async Task WaitFor(Func<bool> ready)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        while (!ready())
            await Task.Delay(20, timeout.Token);
    }

    private static void SendKey(NodifyEditor editor, Key key)
    {
        var source = (HwndSource)PresentationSource.FromVisual(editor)!;
        var press = new KeyEventArgs(Keyboard.PrimaryDevice, source, Environment.TickCount, key) { RoutedEvent = Keyboard.PreviewKeyDownEvent };
        editor.RaiseEvent(press);
        if (!press.Handled)
        {
            press.RoutedEvent = Keyboard.KeyDownEvent;
            editor.RaiseEvent(press);
        }
        editor.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, source, Environment.TickCount, key) { RoutedEvent = Keyboard.KeyUpEvent });
    }
}
#pragma warning restore WPF0001

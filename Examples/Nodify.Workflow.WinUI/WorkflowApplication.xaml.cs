using Microsoft.UI.Xaml;
using Nodify.Samples.WinUI;
using Windows.Graphics;

namespace Nodify.Workflow.WinUI;

public sealed partial class WorkflowApplication : Application
{
    private Window? _window;

    public WorkflowApplication() => InitializeComponent();

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        var workspace = new WorkflowWorkspace();
        _window = new ExampleWindow("Nodify Workflow Designer", workspace);
        _window.Closed += (_, _) => workspace.Dispose();
        _window.AppWindow.Resize(new SizeInt32(1540, 900));
        _window.Activate();
    }
}

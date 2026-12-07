using Microsoft.UI.Xaml;
using Nodify.Samples.WinUI;
using Windows.Graphics;

namespace Nodify.StateMachine.WinUI;

public sealed partial class StateMachineApplication : Application
{
    private Window? _window;

    public StateMachineApplication() => InitializeComponent();

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        _window = new ExampleWindow("Nodify State Machine", new StateMachineWorkspace());
        _window.AppWindow.Resize(new SizeInt32(1540, 900));
        _window.Activate();
    }
}

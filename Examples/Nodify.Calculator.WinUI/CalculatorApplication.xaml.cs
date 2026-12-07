using Microsoft.UI.Xaml;
using Nodify.Samples.WinUI;
using Windows.Graphics;

namespace Nodify.Calculator.WinUI;

public sealed partial class App : Application
{
    private Window? _window;

    public App() => InitializeComponent();

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        _window = new ExampleWindow("Nodify Calculator", new CalculatorWorkspace());
        _window.AppWindow.Resize(new SizeInt32(1100, 720));
        _window.Activate();
    }
}

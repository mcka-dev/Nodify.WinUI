using Microsoft.UI.Xaml;
using Nodify.Samples.WinUI;
using Windows.Graphics;

namespace Nodify.Playground.WinUI;

public sealed partial class PlaygroundApplication : Application
{
    private Window? _window;

    public PlaygroundApplication() => InitializeComponent();

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        _window = new ExampleWindow("Nodify Playground", new PlaygroundWorkspace());
        _window.AppWindow.Resize(new SizeInt32(1440, 840));
        _window.Activate();
    }
}

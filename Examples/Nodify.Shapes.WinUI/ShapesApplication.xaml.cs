using Microsoft.UI.Xaml;
using Nodify.Samples.WinUI;
using Windows.Graphics;

namespace Nodify.Shapes.WinUI;

public sealed partial class ShapesApplication : Application
{
    private Window? _window;

    public ShapesApplication() => InitializeComponent();

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        _window = new ExampleWindow("Nodify Shapes", new ShapesWorkspace());
        _window.AppWindow.Resize(new SizeInt32(1200, 750));
        _window.Activate();
    }
}

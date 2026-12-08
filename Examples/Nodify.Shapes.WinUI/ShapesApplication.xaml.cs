using Microsoft.UI.Windowing;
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
        var workspace = new ShapesWorkspace();
        var window = new ExampleWindow("Nodify Shapes", workspace);
        _window = window;
        workspace.Loaded += SetInitialSize;
        window.Activate();

        void SetInitialSize(object sender, RoutedEventArgs args)
        {
            workspace.Loaded -= SetInitialSize;
            double scale = workspace.XamlRoot.RasterizationScale;
            var appWindow = window.AppWindow;
            var workArea = DisplayArea.GetFromWindowId(appWindow.Id, DisplayAreaFallback.Nearest).WorkArea;
            appWindow.Resize(new SizeInt32(Math.Min((int)Math.Round(1200 * scale), workArea.Width),
                Math.Min((int)Math.Round(650 * scale), workArea.Height)));
        }
    }
}

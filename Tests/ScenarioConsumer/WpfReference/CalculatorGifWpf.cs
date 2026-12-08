using System.Windows;
using System.Windows.Threading;
using Nodify;
using Nodify.Calculator;

namespace ScenarioConsumer.WpfReference;

internal static class CalculatorGifWpf
{
    internal static int Run()
    {
        var app = new Application();
        foreach (string path in new[]
        {
            "Nodify;component/Themes/Dark.xaml",
            "Nodify;component/Themes/FocusVisual.xaml",
            "Nodify.Shared;component/Themes/Icons.xaml",
            "Nodify.Shared;component/Themes/Dark.xaml"
        })
        {
            app.Resources.MergedDictionaries.Add(new ResourceDictionary
            {
                Source = new Uri("pack://application:,,,/" + path)
            });
        }
        app.Resources["OriginalNodeInputStyle"] = new Style(typeof(NodeInput), (Style)app.FindResource(typeof(NodeInput)));
        app.Resources["OriginalNodeOutputStyle"] = new Style(typeof(NodeOutput), (Style)app.FindResource(typeof(NodeOutput)));
        var model = new EditorViewModel();
        var view = new EditorView { DataContext = model };
        var workArea = SystemParameters.WorkArea;
        var window = new Window
        {
            Title = "WPF Calculator GIF contract",
            Content = view,
            Width = Math.Min(1240, workArea.Width - 48),
            Height = Math.Min(760, workArea.Height - 48),
            WindowStartupLocation = WindowStartupLocation.CenterScreen
        };
        window.Loaded += async (_, _) =>
        {
            try
            {
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                await CalculatorGifChecks.VerifyAsync(window, view, model.Calculator, async nested =>
                {
                    view.DataContext = new EditorViewModel { Calculator = nested.InnerCalculator };
                    await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                    return view;
                });
                app.Shutdown(0);
            }
            catch (Exception error)
            {
                Console.Error.WriteLine(error);
                app.Shutdown(1);
            }
        };
        return app.Run(window);
    }
}

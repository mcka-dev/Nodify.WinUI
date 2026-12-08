using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Nodify;
using Windows.Foundation;
using Windows.Graphics;

namespace ScenarioConsumer.WinUI;

public sealed partial class App : Application
{
    private Window? _window;

    public App()
    {
        UnhandledException += (_, args) => Console.Error.WriteLine(args.Exception);
        InitializeComponent();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        try
        {
            OpenWindow();
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            Environment.ExitCode = 1;
            Exit();
        }
    }

    private void OpenWindow()
    {
        string[] commandLine = Environment.GetCommandLineArgs();
        if (commandLine.Contains("--verify-right-click"))
        {
            OpenRightClickWindow();
            return;
        }

        bool verifyNative = commandLine.Contains("--verify-native");
        bool verify = verifyNative || commandLine.Contains("--verify");
        var cards = new ObservableCollection<ScenarioCard>(Enumerable.Range(0, verify ? 95 : 96).Select(NewCard));
        var root = new ScenarioView();
        var editor = root.Editor;
        editor.ItemsSource = cards;
        var curve = CreateConnection(ScenarioCases.Curves[0], root.CreateConnection());
        var edges = new ObservableCollection<ScenarioConnection> { curve };
        if (!verify)
        {
            curve.Source = new Point(280, 104);
            curve.Target = new Point(468, 180);
        }
        editor.Connections = edges;
        editor.RemoveConnectionCommand = new RelayCommand<string>(_ => edges.Clear());
        _window = new Window { Title = "Nodify — Scenario consumer", Content = root };
        _window.AppWindow.Resize(new SizeInt32(1050, 620));
        if (verify)
        {
            Environment.ExitCode = 1;
            root.Loaded += async (_, _) =>
            {
                try
                {
                    await ScenarioCheck.RunAsync(root, cards, edges);
                    if (verifyNative)
                        await NativeScenarioChecks.RunAsync(_window, root, cards);
                    Environment.ExitCode = 0;
                }
                catch (Exception error)
                {
                    Console.Error.WriteLine(error);
                }
                finally
                {
                    _window.Close();
                    Exit();
                }
            };
        }
        _window.Activate();
    }

    private void OpenRightClickWindow()
    {
        var editor = RightClickChecks.CreateEditor();
        var root = new Grid { Children = { editor } };
        var window = new Window { Title = "Nodify WinUI right-click contract", Content = root };
        _window = window;
        window.AppWindow.Resize(new SizeInt32(860, 520));
        window.AppWindow.Move(new PointInt32(30, 50));
        Environment.ExitCode = 1;
        editor.Loaded += async (_, _) =>
        {
            try
            {
                await RightClickChecks.VerifyAsync(window, editor);
                Environment.ExitCode = 0;
            }
            catch (Exception error)
            {
                Console.Error.WriteLine(error);
            }
            finally
            {
                window.Close();
                Exit();
            }
        };
        window.Activate();
    }

    internal static ScenarioCard NewCard(int index)
    {
        var (x, y) = ScenarioCases.CardPosition(index);
        return new ScenarioCard(index, new Point(x, y));
    }

    internal static ScenarioConnection CreateConnection(CurveCase item, ScenarioConnection connection)
    {
        connection.Source = new Point(item.SourceX, item.SourceY);
        connection.Target = new Point(item.TargetX, item.TargetY);
        connection.SourceOrientation = item.VerticalSource ? Orientation.Vertical : Orientation.Horizontal;
        connection.TargetOrientation = item.VerticalTarget ? Orientation.Vertical : Orientation.Horizontal;
        connection.Direction = item.Backward ? ConnectionDirection.Backward : ConnectionDirection.Forward;
        connection.SourceOffsetMode = ConnectionOffsetMode.None;
        connection.TargetOffsetMode = ConnectionOffsetMode.None;
        connection.Spacing = 0;
        connection.Stroke = new SolidColorBrush(Colors.DodgerBlue);
        connection.StrokeThickness = 2;
        connection.Fill = connection.Stroke;
        connection.Text = "Route";
        connection.DataContext = ScenarioCases.Link;
        return connection;
    }
}

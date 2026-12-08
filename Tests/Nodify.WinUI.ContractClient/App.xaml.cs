using Microsoft.UI.Xaml;
using Nodify.Calculator.WinUI;
using Nodify.Playground.WinUI;
using Nodify.Shapes.WinUI;
using Nodify.StateMachine.WinUI;
using Nodify.Workflow.WinUI;
using ScenarioConsumer;

namespace ContractClient;

public sealed partial class App : Application
{
    private Window? _window;

    public App()
    {
        InitializeComponent();
        UnhandledException += (_, args) => Console.Error.WriteLine(args.Exception);
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        Environment.ExitCode = 1;
        string[] commandLine = Environment.GetCommandLineArgs();
        int writeFixture = Array.IndexOf(commandLine, "--write-playground-fixture");
        if (writeFixture >= 0)
        {
            try
            {
                File.WriteAllBytes(commandLine[writeFixture + 1], PlaygroundLoadFixture.Generate());
                Environment.ExitCode = 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex);
            }
            Exit();
            return;
        }
        bool calculatorGif = commandLine.Contains("--calculator-gif");
        if (calculatorGif)
        {
            Nodify.NodifyEditor.AutoFocusFirstElement = false;
            Nodify.NodifyEditor.AutoPanOnNodeFocus = false;
        }
        bool calculator = calculatorGif || commandLine.Contains("--calculator") || commandLine.Contains("--calculator-layout");
        bool shapesLayout = commandLine.Contains("--shapes-layout");
        bool shapes = shapesLayout || commandLine.Contains("--shapes");
        bool playground = commandLine.Contains("--playground") || commandLine.Contains("--playground-layout");
        bool stateMachine = commandLine.Contains("--state-machine") || commandLine.Contains("--state-machine-layout");
        bool workflow = commandLine.Contains("--workflow") || commandLine.Contains("--workflow-layout");
        bool applicationTheme = commandLine.Contains("--nodify-theme");
        bool nativeInput = !commandLine.Contains("--layout-only") && !commandLine.Contains("--calculator-layout") &&
            !commandLine.Contains("--playground-layout") && !commandLine.Contains("--state-machine-layout") &&
            !commandLine.Contains("--workflow-layout") && !shapesLayout && !applicationTheme;
        if (applicationTheme)
        {
            Resources.MergedDictionaries.Add(new ResourceDictionary
            {
                Source = new Uri("ms-appx:///ApplicationTheme.xaml")
            });
        }
        FrameworkElement view = calculator ? new CalculatorWorkspace()
            : shapes ? new ShapesWorkspace() : playground ? new PlaygroundWorkspace()
            : stateMachine ? new StateMachineWorkspace() : workflow ? new WorkflowWorkspace() : new ContractView();
        _window = new Window { Title = "Nodify WinUI contract test", Content = view };
        _window.AppWindow.Resize(calculatorGif ? new Windows.Graphics.SizeInt32(1420, 850)
            : calculator ? new Windows.Graphics.SizeInt32(1080, 670)
            : shapes ? new Windows.Graphics.SizeInt32(1160, 750)
            : workflow ? new Windows.Graphics.SizeInt32(1540, 900)
            : playground || stateMachine ? new Windows.Graphics.SizeInt32(1540, 860) : new Windows.Graphics.SizeInt32(640, 420));
        if (calculatorGif || shapes || playground || stateMachine || workflow)
            _window.AppWindow.Move(new Windows.Graphics.PointInt32(30, 50));
        view.Loaded += async (_, _) =>
        {
            try
            {
                if (view is CalculatorWorkspace workspace && calculatorGif)
                {
                    var parent = workspace.Model.SelectedEditor!;
                    var graph = await CalculatorGifChecks.ReadyAsync(() => CalculatorGifChecks.Find<CalculatorGraph>(workspace,
                        candidate => ReferenceEquals(candidate.Calculator, parent.Calculator)), "the root Calculator view");
                    await CalculatorGifChecks.VerifyAsync(_window, graph, parent.Calculator, async nested =>
                    {
                        return await CalculatorGifChecks.ReadyAsync(() => CalculatorGifChecks.Find<CalculatorGraph>(workspace,
                            candidate => ReferenceEquals(candidate.Calculator, nested.InnerCalculator)), "the child Calculator view");
                    });
                }
                else if (view is CalculatorWorkspace calculatorWorkspace)
                    await ContractView.VerifyCalculatorAsync(_window, calculatorWorkspace, nativeInput);
                else if (view is ShapesWorkspace shapesWorkspace)
                    await ContractView.VerifyShapesAsync(_window, shapesWorkspace, nativeInput);
                else if (view is PlaygroundWorkspace playgroundWorkspace)
                    await ContractView.VerifyPlaygroundAsync(_window, playgroundWorkspace, nativeInput);
                else if (view is StateMachineWorkspace stateMachineWorkspace)
                    await ContractView.VerifyStateMachineAsync(_window, stateMachineWorkspace, nativeInput);
                else if (view is WorkflowWorkspace workflowWorkspace)
                    await ContractView.VerifyWorkflowAsync(_window, workflowWorkspace, nativeInput);
                else if (applicationTheme)
                    await ((ContractView)view).VerifyApplicationThemeAsync();
                else
                    await ((ContractView)view).VerifyAsync(_window, nativeInput);
                Console.WriteLine(nativeInput ? "PASS WinUI contract including native input" : "PASS WinUI contract without native input");
                Environment.ExitCode = 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex);
            }
            finally
            {
                if (view is WorkflowWorkspace workflowWorkspace)
                    workflowWorkspace.Dispose();
                _window.Close();
                Exit();
            }
        };
        if (nativeInput)
            _window.Activate();
        else
            _window.AppWindow.Show(activateWindow: false);
    }
}

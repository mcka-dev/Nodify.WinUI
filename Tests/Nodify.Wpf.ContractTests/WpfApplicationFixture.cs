using System.Windows;
using System.Windows.Threading;
using Xunit;

[assembly: AssemblyFixture(typeof(Nodify.Wpf.ContractTests.WpfApplicationFixture))]

namespace Nodify.Wpf.ContractTests;

public sealed class WpfApplicationFixture : IAsyncLifetime
{
    private readonly TaskCompletionSource<Application> _ready = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public async ValueTask InitializeAsync()
    {
        var thread = new Thread(() =>
        {
            try
            {
                _ready.SetResult(new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown });
                Dispatcher.Run();
            }
            catch (Exception error)
            {
                _ready.TrySetException(error);
            }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        await _ready.Task.WaitAsync(TimeSpan.FromSeconds(15));
    }

    internal async Task Run(Action action)
    {
        var application = await _ready.Task;
        await application.Dispatcher.InvokeAsync(action).Task.WaitAsync(TimeSpan.FromSeconds(30));
    }

    internal async Task RunAsync(Func<Task> action)
    {
        var application = await _ready.Task;
        await application.Dispatcher.InvokeAsync(action).Task.Unwrap().WaitAsync(TimeSpan.FromSeconds(30));
    }

    public async ValueTask DisposeAsync()
    {
        var application = await _ready.Task;
        await application.Dispatcher.InvokeAsync(application.Shutdown).Task;
    }
}

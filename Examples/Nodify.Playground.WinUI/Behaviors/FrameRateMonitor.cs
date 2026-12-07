using Microsoft.UI.Xaml.Media;

namespace Nodify.Playground.WinUI;

internal sealed class FrameRateMonitor(Action<int> publish)
{
    private bool _running;
    private TimeSpan? _start;
    private TimeSpan _lastFrame;
    private int _frames;
    private int _previousRate;

    public void SetEnabled(bool enabled)
    {
        if (_running == enabled)
            return;

        _running = enabled;
        if (enabled)
        {
            CompositionTarget.Rendering += OnRendering;
        }
        else
        {
            CompositionTarget.Rendering -= OnRendering;
            _start = null;
            _frames = 0;
            _previousRate = 0;
            publish(0);
        }
    }

    private void OnRendering(object? sender, object args)
    {
        if (args is not RenderingEventArgs frame)
            return;

        var timestamp = frame.RenderingTime;
        if (_start is not { } start)
        {
            _start = _lastFrame = timestamp;
            return;
        }
        if (timestamp <= _lastFrame)
            return;

        _lastFrame = timestamp;
        _frames++;
        var elapsed = timestamp - start;
        if (elapsed < TimeSpan.FromMilliseconds(500))
            return;

        int rate = (int)Math.Round(_frames / elapsed.TotalSeconds);
        _start = timestamp;
        _frames = 0;
        if (_previousRate != rate)
        {
            _previousRate = rate;
            publish(rate);
        }
    }
}

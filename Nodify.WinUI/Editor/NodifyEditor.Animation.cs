using System;
using System.Diagnostics;
using Microsoft.UI.Dispatching;
using Windows.Foundation;

namespace Nodify;

public partial class NodifyEditor
{
    private DispatcherQueueTimer? _animation;
    private TypedEventHandler<DispatcherQueueTimer, object>? _animationTick;
    private Action? _restoreInput;

    public void BringIntoView(Point point, bool animated = true, Action? onFinish = null)
    {
        Point from = ViewportLocation;
        var to = new Point(point.X - ViewportSize.Width / 2, point.Y - ViewportSize.Height / 2);
        if (!animated || from == to)
        {
            ViewportLocation = to;
            onFinish?.Invoke();
            return;
        }

        StopAnimation();
        double dx = to.X - from.X;
        double dy = to.Y - from.Y;
        double distance = Math.Sqrt(dx * dx + dy * dy);
        double duration = Math.Max(0.1, Math.Min(distance / (BringIntoViewSpeed + distance / 10) * ViewportZoom, BringIntoViewMaxDuration));
        BeginPanning();
        DisablePanning = true;
        DisableZooming = true;
        _restoreInput = () =>
        {
            EndPanning();
            DisablePanning = false;
            DisableZooming = false;
        };
        Animate(duration, t => ViewportLocation = new Point(from.X + dx * t, from.Y + dy * t), onFinish);
    }

    public void ResetViewport(bool animated = true, Action? onFinish = null)
    {
        BringIntoView(new Point(ViewportSize.Width / 2, ViewportSize.Height / 2), animated, () =>
        {
            double from = ViewportZoom;
            if (animated)
                Animate(BringIntoViewMaxDuration, t => ViewportZoom = from + (1 - from) * t, onFinish);
            else
            {
                ViewportZoom = 1;
                onFinish?.Invoke();
            }
        });
    }

    private void Animate(double seconds, Action<double> apply, Action? onFinish)
    {
        StopTimer();
        var clock = Stopwatch.StartNew();
        var timer = DispatcherQueue.CreateTimer();
        timer.Interval = TimeSpan.FromMilliseconds(16);
        _animation = timer;
        _animationTick = (_, _) =>
        {
            if (_animation != timer)
                return;
            double progress = seconds <= 0 ? 1 : Math.Min(1, clock.Elapsed.TotalSeconds / seconds);
            apply(progress);
            if (progress == 1 && _animation == timer)
            {
                StopAnimation();
                onFinish?.Invoke();
            }
        };
        timer.Tick += _animationTick;
        timer.Start();
    }

    private void StopAnimation()
    {
        StopTimer();
        var restore = _restoreInput;
        _restoreInput = null;
        restore?.Invoke();
    }

    private void StopTimer()
    {
        if (_animation is { } timer)
        {
            timer.Stop();
            timer.Tick -= _animationTick;
            _animationTick = null;
            _animation = null;
        }
    }
}

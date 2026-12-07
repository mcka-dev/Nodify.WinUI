using ObservableCollections;
using R3;

namespace Nodify.Workflow.Designer;

internal sealed class ClampedViewportProperty(ObservableList<WorkflowStepViewModel> steps, BindableReactiveProperty<Size> viewportSize)
    : BindableReactiveProperty<Point>
{
    private double _minX = double.MaxValue;
    private double _minY = double.MaxValue;
    private double _maxX = double.MinValue;
    private double _maxY = double.MinValue;

    private readonly Dictionary<WorkflowStepViewModel, IDisposable> _stepSubscriptions = [];
    private readonly CompositeDisposable _collectionSubscriptions = new();

    public int EdgePadding { get; set; } = 50;

    public void ObserveStepChanges()
    {
        // Subscribe to existing steps
        foreach (var step in steps)
        {
            SubscribeToStep(step);
        }

        // Subscribe to collection changes
        RecalculateBounds();
        _collectionSubscriptions.Add(steps.ObserveAdd().Subscribe(e =>
        {
            SubscribeToStep(e.Value);
            RecalculateBounds();
        }));
        _collectionSubscriptions.Add(steps.ObserveRemove().Subscribe(e => UnsubscribeFromStep(e.Value)));
        _collectionSubscriptions.Add(steps.ObserveClear().Subscribe(_ => ClearSubscriptions()));
    }

    public void StopObserving()
    {
        _collectionSubscriptions.Dispose();
        ClearSubscriptions();
    }

    private void SubscribeToStep(WorkflowStepViewModel step)
    {
        if (_stepSubscriptions.ContainsKey(step))
            return;
        var subscription = new CompositeDisposable
        {
            step.Position.Skip(1).Subscribe(_ => RecalculateBounds()),
            step.Size.Skip(1).Subscribe(_ => RecalculateBounds())
        };
        _stepSubscriptions[step] = subscription;
    }

    private void UnsubscribeFromStep(WorkflowStepViewModel step)
    {
        if (!steps.Contains(step) && _stepSubscriptions.Remove(step, out var subscription))
        {
            subscription.Dispose();
        }
        RecalculateBounds();
    }

    private void ClearSubscriptions()
    {
        foreach (var subscription in _stepSubscriptions.Values)
        {
            subscription.Dispose();
        }
        _stepSubscriptions.Clear();
        RecalculateBounds();
    }

    private void RecalculateBounds()
    {
        if (steps.Count == 0)
        {
            _minX = double.MaxValue;
            _minY = double.MaxValue;
            _maxX = double.MinValue;
            _maxY = double.MinValue;
            return;
        }

        double minX = double.MaxValue;
        double minY = double.MaxValue;
        double maxX = double.MinValue;
        double maxY = double.MinValue;

        foreach (var step in steps)
        {
            var pos = step.Position.Value;
            var size = step.Size.Value;

            minX = Math.Min(minX, pos.X);
            minY = Math.Min(minY, pos.Y);
            maxX = Math.Max(maxX, pos.X + size.Width);
            maxY = Math.Max(maxY, pos.Y + size.Height);
        }

        _minX = minX;
        _minY = minY;
        _maxX = maxX;
        _maxY = maxY;
    }

    protected override void OnValueChanging(ref Point value)
    {
        var size = viewportSize.Value;
        if (size.Width == 0 || size.Height == 0)
        {
            return;
        }

        var (min, max) = GetViewportBounds(size);
        value = new Point(Math.Clamp(value.X, min.X, max.X), Math.Clamp(value.Y, min.Y, max.Y));
    }

    private (Point, Point) GetViewportBounds(Size viewportSize)
    {
        if (steps.Count == 0)
        {
            return (new Point(double.MinValue, double.MinValue), new Point(double.MaxValue, double.MaxValue));
        }

        double minBoundX = _minX - EdgePadding;
        double minBoundY = _minY - EdgePadding;
        double maxBoundX = _maxX + EdgePadding - viewportSize.Width;
        double maxBoundY = _maxY + EdgePadding - viewportSize.Height;

        return (
            new Point(Math.Min(minBoundX, maxBoundX), Math.Min(minBoundY, maxBoundY)),
            new Point(Math.Max(minBoundX, maxBoundX), Math.Max(minBoundY, maxBoundY))
        );
    }
}

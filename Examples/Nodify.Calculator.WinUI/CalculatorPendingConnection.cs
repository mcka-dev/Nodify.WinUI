using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Nodify.Events;

namespace Nodify.Calculator.WinUI;

/// <summary>Keeps the pending line on the canvas while Calculator waits for an operation.</summary>
public sealed class CalculatorPendingConnection : PendingConnection
{
    public static readonly DependencyProperty IsSessionVisibleProperty = DependencyProperty.Register(
        nameof(IsSessionVisible), typeof(bool), typeof(CalculatorPendingConnection),
        new PropertyMetadata(false, (sender, _) => ((CalculatorPendingConnection)sender).UpdateVisibility()));

    public CalculatorPendingConnection()
    {
        // Each live editor needs its own dash collection for the native Path.
        StrokeDashArray = new DoubleCollection { 4, 4 };
    }

    public bool IsSessionVisible
    {
        get => (bool)GetValue(IsSessionVisibleProperty);
        set => SetValue(IsSessionVisibleProperty, value);
    }

    protected override void OnPendingConnectionCompleted(object? sender, PendingConnectionEventArgs args)
    {
        base.OnPendingConnectionCompleted(sender, args);
        // Keep the visual without extending the editor's pointer session.
        UpdateVisibility();
    }

    private void UpdateVisibility() =>
        Visibility = IsVisible || IsSessionVisible ? Visibility.Visible : Visibility.Collapsed;
}

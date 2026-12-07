using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Nodify;

/// <summary>Displays the number of a pending connection target.</summary>
public partial class HotKeyControl : Control
{
    public static readonly DependencyProperty NumberProperty = DependencyProperty.Register(
        nameof(Number), typeof(int), typeof(HotKeyControl), new PropertyMetadata(0));

    public HotKeyControl()
    {
        DefaultStyleKey = typeof(HotKeyControl);
        IsTabStop = false;
        IsHitTestVisible = false;
    }

    public int Number
    {
        get => (int)GetValue(NumberProperty);
        set => SetValue(NumberProperty, value);
    }
}

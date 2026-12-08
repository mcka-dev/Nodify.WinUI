using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;

namespace ScenarioConsumer.WinUI;

public sealed partial class ScenarioView : UserControl
{
    public ScenarioView() => InitializeComponent();

    public ScenarioNodifyEditor Editor => Graph;

    internal ToggleButton Cutting => CuttingToggle;

    internal ScenarioConnection CreateConnection() =>
        (ScenarioConnection)((DataTemplate)Resources["ConsumerConnection"]).LoadContent();
}

using Microsoft.UI.Xaml;
using Nodify;

namespace ScenarioConsumer.WinUI;

public sealed partial class ScenarioConnector : Connector
{
    internal FrameworkElement AnchorElement => Thumb;
}

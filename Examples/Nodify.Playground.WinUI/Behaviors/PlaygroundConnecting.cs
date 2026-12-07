using Nodify.Interactivity;

namespace Nodify.Playground.WinUI;

internal sealed class PlaygroundConnecting(Connector connector) : ConnectorState.Connecting(connector)
{
    protected override bool CanBegin => base.CanBegin &&
        (Element.Editor is not PlaygroundEditor editor || !editor.IsRetargeting);

    protected override bool IsToggle => Element.Editor is PlaygroundEditor editor
        ? editor.Settings.StickyConnections : base.IsToggle;
}

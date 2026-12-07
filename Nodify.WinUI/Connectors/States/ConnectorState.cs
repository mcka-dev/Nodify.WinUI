namespace Nodify.Interactivity;

public static partial class ConnectorState
{
    public static bool EnableToggledConnectingMode { get; set; }

    internal static void RegisterDefaultHandlers()
    {
        InputProcessor.Shared<Connector>.RegisterHandlerFactory(connector => new Disconnect(connector));
        InputProcessor.Shared<Connector>.RegisterHandlerFactory(connector => new Connecting(connector));
        InputProcessor.Shared<Connector>.RegisterHandlerFactory(connector => new Default(connector));
    }
}

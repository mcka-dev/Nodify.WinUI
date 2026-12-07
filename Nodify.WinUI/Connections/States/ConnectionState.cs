namespace Nodify.Interactivity;

public static partial class ConnectionState
{
    internal static void RegisterDefaultHandlers()
    {
        InputProcessor.Shared<BaseConnection>.RegisterHandlerFactory(connection => new Disconnect(connection));
        InputProcessor.Shared<BaseConnection>.RegisterHandlerFactory(connection => new Split(connection));
    }
}

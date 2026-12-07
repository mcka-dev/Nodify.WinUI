namespace Nodify.Interactivity;

public static partial class MinimapState
{
    public static bool EnableToggledPanningMode { get; set; }

    internal static void RegisterDefaultHandlers()
    {
        InputProcessor.Shared<Minimap>.RegisterHandlerFactory(minimap => new Panning(minimap));
        InputProcessor.Shared<Minimap>.RegisterHandlerFactory(minimap => new Zooming(minimap));
        InputProcessor.Shared<Minimap>.RegisterHandlerFactory(minimap => new KeyboardNavigation(minimap));
    }
}

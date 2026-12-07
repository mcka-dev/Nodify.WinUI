namespace Nodify.Interactivity;

public static partial class EditorState
{
    internal static void RegisterDefaultHandlers()
    {
        InputProcessor.Shared<NodifyEditor>.RegisterHandlerFactory(editor => new Panning(editor));
        InputProcessor.Shared<NodifyEditor>.RegisterHandlerFactory(editor => new PanningWithMouseWheel(editor));
        InputProcessor.Shared<NodifyEditor>.RegisterHandlerFactory(editor => new Selecting(editor));
        InputProcessor.Shared<NodifyEditor>.RegisterHandlerFactory(editor => new Zooming(editor));
        InputProcessor.Shared<NodifyEditor>.RegisterHandlerFactory(editor => new PushingItems(editor));
        InputProcessor.Shared<NodifyEditor>.RegisterHandlerFactory(editor => new Cutting(editor));
        InputProcessor.Shared<NodifyEditor>.RegisterHandlerFactory(editor => new KeyboardNavigation(editor));
    }
}

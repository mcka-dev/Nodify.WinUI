namespace Nodify.Interactivity;

public static partial class EditorState
{
    public static bool EnableToggledSelectingMode { get; set; }
    public static bool AllowPanningWhileSelecting { get; set; } = true;
    public static bool AllowPanningWhileCutting { get; set; }
    public static bool AllowPanningWhilePushingItems { get; set; }
    public static bool AllowZoomingWhileSelecting { get; set; } = true;
    public static bool AllowZoomingWhileCutting { get; set; } = true;
    public static bool AllowZoomingWhilePanning { get; set; } = true;
    public static bool AllowZoomingWhilePushingItems { get; set; } = true;

    public static bool EnableToggledPanningMode { get; set; }
    public static bool EnableToggledCuttingMode { get; set; }
    public static bool EnableToggledPushingItemsMode { get; set; }
}

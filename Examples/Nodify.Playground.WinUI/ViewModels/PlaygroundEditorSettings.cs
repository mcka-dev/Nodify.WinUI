using CommunityToolkit.Mvvm.ComponentModel;

namespace Nodify.Playground.WinUI;

public sealed partial class PlaygroundEditorSettings : ObservableObject
{
    [ObservableProperty]
    public partial bool EnableRealtimeSelection { get; set; } = true;

    [ObservableProperty]
    public partial bool SelectableNodes { get; set; } = true;

    [ObservableProperty]
    public partial bool DraggableNodes { get; set; } = true;

    [ObservableProperty]
    public partial bool CanSelectMultipleNodes { get; set; } = true;

    public uint DirectionalArrowsCount { get; } = 3;

    [ObservableProperty]
    public partial bool AnimateConnections { get; set; }

    [ObservableProperty]
    public partial bool SelectableConnections { get; set; } = true;

    [ObservableProperty]
    public partial bool CanSelectMultipleConnections { get; set; } = true;

    [ObservableProperty]
    public partial bool EnablePendingConnectionSnapping { get; set; } = true;

    [ObservableProperty]
    public partial bool EnablePendingConnectionPreview { get; set; } = true;

    [ObservableProperty]
    public partial bool AllowConnectingToConnectorsOnly { get; set; }

    [ObservableProperty]
    public partial bool DisableAutoPanning { get; set; }

    [ObservableProperty]
    public partial bool DisablePanning { get; set; }

    [ObservableProperty]
    public partial bool DisableZooming { get; set; }

    [ObservableProperty]
    public partial double AutoPanningSpeed { get; set; } = 15;

    [ObservableProperty]
    public partial double AutoPanningEdgeDistance { get; set; } = 15;

    [ObservableProperty]
    public partial double Zoom { get; set; } = 1;

    [ObservableProperty]
    public partial double MinZoom { get; set; } = 0.1;

    [ObservableProperty]
    public partial double MaxZoom { get; set; } = 2;

    [ObservableProperty]
    public partial bool DisableMinimapControls { get; set; }

    [ObservableProperty]
    public partial bool ResizeToViewport { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MinimapMaxViewportOffset))]
    public partial double MinimapOffsetX { get; set; } = 2000;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MinimapMaxViewportOffset))]
    public partial double MinimapOffsetY { get; set; } = 2000;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(GridCellSize))]
    public partial double GridSpacing { get; set; } = 15;

    [ObservableProperty]
    public partial Point ViewportLocation { get; set; }

    [ObservableProperty]
    public partial double LocationX { get; set; }

    [ObservableProperty]
    public partial double LocationY { get; set; }

    [ObservableProperty]
    public partial string ViewportText { get; private set; } = string.Empty;

    public uint GridCellSize => (uint)Clamp(GridSpacing, 1, uint.MaxValue, 15);
    public Size MinimapMaxViewportOffset => new(Clamp(MinimapOffsetX, 0, float.MaxValue, 2000),
        Clamp(MinimapOffsetY, 0, float.MaxValue, 2000));

    internal void UpdateViewport(Point location, Size size, double zoom) =>
        ViewportText = $"Location {location.X:F2}, {location.Y:F2}   Viewport {size.Width:F0} × {size.Height:F0}   Zoom {zoom:F2}";

    partial void OnViewportLocationChanged(Point value)
    {
        LocationX = value.X;
        LocationY = value.Y;
    }

    partial void OnLocationXChanged(double value)
    {
        if (double.IsFinite(value))
            ViewportLocation = new(value, ViewportLocation.Y);
    }

    partial void OnLocationYChanged(double value)
    {
        if (double.IsFinite(value))
            ViewportLocation = new(ViewportLocation.X, value);
    }

    private static double Clamp(double value, double minimum, double maximum, double fallback) =>
        double.IsFinite(value) ? Math.Clamp(value, minimum, maximum) : fallback;
}

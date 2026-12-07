using Nodify;
using Windows.Foundation;

namespace ContractClient;

public sealed partial class ContractView
{
    private static async Task CheckZoomLimitsAndBringAreaAsync(NodifyEditor editor)
    {
        editor.MaxViewportZoom = 4;
        editor.ViewportZoom = 3;
        editor.MinViewportZoom = 5;
        Require(editor.MaxViewportZoom == 5 && editor.ViewportZoom == 5, "Minimum did not constrain maximum and zoom.");
        editor.MinViewportZoom = 0;
        Require(editor.MinViewportZoom == 0.1 && editor.MaxViewportZoom == 4 && editor.ViewportZoom == 3,
            "Relaxing zoom limits lost the requested zoom or maximum.");
        editor.ResetViewport(animated: false);
        editor.MaxViewportZoom = 2;

        editor.BringIntoView(new Rect(30, 20, 10, 10), offsetFromEdge: 8);
        Require(!editor.IsPanning && editor.ViewportLocation == default, "Contained rectangle moved the camera.");
        editor.BringIntoView(new Rect(182, 108, 24, 21), offsetFromEdge: 8);
        await WaitForAsync(() => !editor.IsPanning, "Bring partially visible rectangle inside");
        CheckPoint(editor.ViewportLocation, 14, 17, "Padding on partially visible rectangle");
        editor.BringIntoView(new Rect(400, 200, 20, 10));
        await WaitForAsync(() => !editor.IsPanning, "Center a rectangle");
        CheckPoint(editor.ViewportLocation, 310, 145, "Centered rectangle");

        editor.DisablePanning = true;
        editor.DisableZooming = true;
        int first = 0, last = 0;
        editor.BringIntoView(new Point(230, 160), onFinish: () => first++);
        editor.BringIntoView(new Point(140, 90), onFinish: () => last++);
        await WaitForAsync(() => last == 1, "Completion of replacement camera animation");
        Require(first == 0 && !editor.IsPanning && !editor.DisablePanning && !editor.DisableZooming,
            "Replacing the animation did not match WPF completion and input state.");
        CheckPoint(editor.ViewportLocation, 40, 30, "Replacement animation destination");
        var completions = new List<string>();
        editor.BringIntoView(new Point(230, 160), onFinish: () => completions.Add("animated"));
        editor.BringIntoView(new Point(160, 90), animated: false, onFinish: () => completions.Add("immediate"));
        Require(completions.SequenceEqual(new[] { "immediate" }), "Immediate movement deferred its completion.");
        await WaitForAsync(() => completions.Count == 2, "Completion of active animation after immediate move");
        Require(completions.SequenceEqual(new[] { "immediate", "animated" }) && !editor.IsPanning && !editor.DisableZooming && !editor.DisablePanning,
            "Immediate movement changed animation completion order or input state.");
        editor.ResetViewport(animated: false);
        Console.WriteLine("PASS zoom limits, rectangle centering and padding, replacement animation and input state");
    }
}

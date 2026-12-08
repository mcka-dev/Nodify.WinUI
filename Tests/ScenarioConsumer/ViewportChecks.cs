using Nodify;
#if SCENARIO_WPF
using System.Windows;
#else
using Windows.Foundation;
#endif
using static ScenarioConsumer.ScenarioCases;

namespace ScenarioConsumer;

internal static class ViewportChecks
{
    internal static void VerifyZoomLimits(NodifyEditor editor, NodifyEditor derivedWithDefaultZoom)
    {
        var standard = new NodifyEditor();
        CheckNumber("minimum.standard-default", standard.MinViewportZoom, 0.1);
        standard.MinViewportZoom = ScenarioMinimumZoom;
        standard.ViewportZoom = 0;
        CheckNumber("minimum.standard-applied", standard.ViewportZoom, 0.1);
        CheckNumber("minimum.derived-default", derivedWithDefaultZoom.MinViewportZoom, 0.1);

        CheckNumber("minimum.effective", editor.MinViewportZoom, ScenarioMinimumZoom);
        editor.ViewportZoom = 0.005;
        CheckNumber("minimum.applied", editor.ViewportZoom, ScenarioMinimumZoom);
        editor.MinViewportZoom = -1;
        CheckNumber("minimum.negative", editor.MinViewportZoom, ScenarioMinimumZoom);
        editor.ViewportZoom = 0;
        CheckNumber("minimum.zero-zoom", editor.ViewportZoom, ScenarioMinimumZoom);
        editor.ViewportZoom = 4;
        CheckNumber("maximum.applied", editor.ViewportZoom, 2);

        editor.MaxViewportZoom = 0.05;
        editor.MinViewportZoom = 0.1;
        CheckNumber("maximum.raised-to-minimum", editor.MaxViewportZoom, 0.1);
        CheckNumber("zoom.clamped-by-new-minimum", editor.ViewportZoom, 0.1);

        editor.MinViewportZoom = ScenarioMinimumZoom;
        CheckNumber("maximum.restored", editor.MaxViewportZoom, 0.05);
        CheckNumber("zoom.clamped-by-restored-maximum", editor.ViewportZoom, 0.05);
        editor.MaxViewportZoom = 2;
        CheckNumber("zoom.recoerced-at-default-maximum", editor.ViewportZoom, 2);

        editor.ViewportZoom = 0.1;
        editor.ViewportLocation = new Point(-10, -20);
        var anchor = new Point(50, 80);
        editor.ZoomAtPosition(0.1, anchor);
        CheckNumber("zoom.anchored-minimum", editor.ViewportZoom, ScenarioMinimumZoom);
        CheckNumber("zoom.anchor-screen-x", (anchor.X - editor.ViewportLocation.X) * editor.ViewportZoom, 6);
        CheckNumber("zoom.anchor-screen-y", (anchor.Y - editor.ViewportLocation.Y) * editor.ViewportZoom, 10);
    }

    internal static void VerifyFitToScreen(NodifyEditor editor)
    {
        double margin = 2 * NodifyEditor.FitToScreenExtentMargin;
        var wideArea = new Rect(-1000, -500,
            editor.ActualWidth / 0.01 - margin, editor.ActualHeight / 0.01 - margin);
        editor.ViewportZoom = 1;
        editor.FitToScreen(wideArea);
        CheckNumber("fit.below-minimum.zoom", editor.ViewportZoom, ScenarioMinimumZoom);
        CheckCenter("fit.below-minimum", wideArea);

        var areaInRange = new Rect(-300, -100,
            editor.ActualWidth / 0.05 - margin, editor.ActualHeight / 0.05 - margin);
        editor.FitToScreen(areaInRange);
        CheckNumber("fit.in-range.zoom", editor.ViewportZoom, 0.05);
        CheckCenter("fit.in-range", areaInRange);

        editor.MaxViewportZoom = 0.2;
        var smallArea = new Rect(-20, -40, 100, 100);
        editor.FitToScreen(smallArea);
        CheckNumber("fit.above-maximum.zoom", editor.ViewportZoom, 0.2);
        CheckCenter("fit.above-maximum", smallArea);

        editor.MaxViewportZoom = 2;
        var graph = editor.ItemsExtent;
        Require(graph.Width > 10000 && graph.Height > 0, "The arranged graph extent is unavailable");
        double ideal = Math.Min(editor.ActualWidth / (graph.Width + margin),
            editor.ActualHeight / (graph.Height + margin));
        Require(ideal < 0.1, "The graph must require a zoom below the standard minimum");
        editor.FitToScreen();
        Require(Math.Abs(editor.ViewportZoom - Math.Clamp(ideal, ScenarioMinimumZoom, 2)) < 0.000001,
            "FitToScreen did not use the graph extent and the effective zoom limits");
        Record("fit.graph.zoom-within-limits", true);
        CheckCenter("fit.graph", graph);

        void CheckCenter(string name, Rect bounds)
        {
            double dx = editor.ViewportLocation.X + editor.ViewportSize.Width / 2 - (bounds.X + bounds.Width / 2);
            double dy = editor.ViewportLocation.Y + editor.ViewportSize.Height / 2 - (bounds.Y + bounds.Height / 2);
            CheckNumber(name + ".center-offset-x", dx, 0);
            CheckNumber(name + ".center-offset-y", dy, 0);
        }
    }

    private static void CheckNumber(string name, double actual, double expected)
    {
        Require(Math.Abs(actual - expected) < 0.000001, $"{name}: expected {expected}, got {actual}");
        Record(name, expected == 0 ? 0 : actual);
    }
}

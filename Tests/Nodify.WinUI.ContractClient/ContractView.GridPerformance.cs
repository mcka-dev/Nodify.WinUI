using System.Diagnostics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Nodify.Samples.WinUI;
using Windows.Foundation;
using GridPath = Microsoft.UI.Xaml.Shapes.Path;

namespace ContractClient;

public sealed partial class ContractView
{
    private static void VerifyGridUpdatePerformance()
    {
        var host = new Canvas();
        var fine = new GridPath();
        var coarse = new GridPath();
        host.Children.Add(fine);
        host.Children.Add(coarse);
        var grid = new GraphGrid(host, fine, coarse);
        var size = new Size(1440, 900);
        grid.Update(default, size, 0.9, 15);
        grid.Update(default, size, 1, 15);
        var initialFine = fine.Data;
        var initialCoarse = coarse.Data;
        var clip = host.Clip;

        Measure("pan", 2048, i => grid.Update(new Point(i * 0.75, i * -0.5), size, 1, 15));
        Measure("zoom", 512, i => grid.Update(default, size, 0.9 + (i % 64) / 128d, 15));
        Measure("resize", 512, i => grid.Update(default, new Size(1400 + i % 64, 900), 1, 15));
        Require(ReferenceEquals(fine.Data, initialFine) && ReferenceEquals(coarse.Data, initialCoarse) &&
            ReferenceEquals(host.Clip, clip), "Steady grid updates recreated geometry or the viewport clip.");

        var large = new Size(3840, 2160);
        grid.Update(new Point(-3, 5), large, 0.4, 15);
        var expandedFine = fine.Data;
        Require(!ReferenceEquals(expandedFine, initialFine) && host.Clip.Rect == new Rect(0, 0, 3840, 2160) &&
            fine.RenderTransform is CompositeTransform { ScaleX: 6, ScaleY: 6 } transform &&
            expandedFine.Bounds.Width * transform.ScaleX + transform.TranslateX >= large.Width &&
            expandedFine.Bounds.Height * transform.ScaleY + transform.TranslateY >= large.Height &&
            Math.Abs(fine.StrokeThickness * transform.ScaleX - 1) < 0.001,
            "An expanded grid must cover the viewport and preserve the stroke width.");

        grid.Update(default, large, 0.1, 15);
        Require(fine.Visibility == Visibility.Collapsed && coarse.Visibility == Visibility.Visible,
            "Only the coarse grid should render below the fine-grid threshold.");
        grid.Update(default, large, 0.4, 15);
        Require(fine.Visibility == Visibility.Visible && ReferenceEquals(fine.Data, expandedFine),
            "Showing fine grid lines again should reuse their geometry.");
        Console.WriteLine("PASS grid updates reuse geometry and preserve coverage, visibility and stroke width");

        static void Measure(string name, int count, Action<int> update)
        {
            for (int i = 0; i < 128; i++)
                update(i);

            var startBytes = GC.GetAllocatedBytesForCurrentThread();
            var startTime = Stopwatch.GetTimestamp();
            for (int i = 0; i < count; i++)
                update(i);
            var elapsed = Stopwatch.GetElapsedTime(startTime);
            var bytes = GC.GetAllocatedBytesForCurrentThread() - startBytes;
            Console.WriteLine($"GRID {name}: {elapsed.TotalMicroseconds / count:F2} µs/update, {bytes / (double)count:F0} B/update");
            Require(bytes == 0, $"Steady grid {name} allocated {bytes} bytes over {count} updates.");
        }
    }
}

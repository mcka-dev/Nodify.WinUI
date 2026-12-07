using System.Windows;

namespace Nodify.Wpf.ContractTests;

internal sealed class PlaygroundProbeEditor : NodifyEditor
{
    public void MovePointer(Point point) => MouseLocation = point;
}

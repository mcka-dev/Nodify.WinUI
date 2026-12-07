using System.Windows;

namespace Nodify.Wpf.ContractTests;

internal static class PointExtensions
{
    public static Point ToWpfPoint(this (double X, double Y) coordinates)
        => new(coordinates.X, coordinates.Y);
}

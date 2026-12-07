using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace Nodify;

/// <summary>Draws the non-interactive cutting overlay and its endpoint markers.</summary>
[TemplatePart(Name = "PART_Line", Type = typeof(Path))]
[TemplatePart(Name = "PART_StartMarker", Type = typeof(Ellipse))]
[TemplatePart(Name = "PART_EndMarker", Type = typeof(Ellipse))]
public partial class CuttingLine : Control
{
    public static readonly DependencyProperty StartPointProperty = DependencyProperty.Register(
        nameof(StartPoint), typeof(Point), typeof(CuttingLine), new PropertyMetadata(default(Point), OnAppearanceChanged));
    public static readonly DependencyProperty EndPointProperty = DependencyProperty.Register(
        nameof(EndPoint), typeof(Point), typeof(CuttingLine), new PropertyMetadata(default(Point), OnAppearanceChanged));
    public static readonly DependencyProperty StrokeProperty = DependencyProperty.Register(
        nameof(Stroke), typeof(Brush), typeof(CuttingLine), new PropertyMetadata(null));
    public static readonly DependencyProperty FillProperty = DependencyProperty.Register(
        nameof(Fill), typeof(Brush), typeof(CuttingLine), new PropertyMetadata(null));
    public static readonly DependencyProperty StrokeThicknessProperty = DependencyProperty.Register(
        nameof(StrokeThickness), typeof(double), typeof(CuttingLine), new PropertyMetadata(1d, OnAppearanceChanged));
    public static readonly DependencyProperty StrokeDashArrayProperty = DependencyProperty.Register(
        nameof(StrokeDashArray), typeof(DoubleCollection), typeof(CuttingLine), new PropertyMetadata(null));
    public static readonly DependencyProperty IsOverElementProperty = PendingConnection.IsOverElementProperty;

    private readonly LineGeometry _line = new();
    private Ellipse? _startMarker;
    private Ellipse? _endMarker;

    public CuttingLine()
    {
        DefaultStyleKey = typeof(CuttingLine);
        IsHitTestVisible = false;
        IsEnabled = false;
    }

    public static bool GetIsOverElement(UIElement element) => PendingConnection.GetIsOverElement(element);

    public static void SetIsOverElement(UIElement element, bool value) => PendingConnection.SetIsOverElement(element, value);

    public Point StartPoint { get => (Point)GetValue(StartPointProperty); set => SetValue(StartPointProperty, value); }
    public Point EndPoint { get => (Point)GetValue(EndPointProperty); set => SetValue(EndPointProperty, value); }
    public Brush? Stroke { get => (Brush?)GetValue(StrokeProperty); set => SetValue(StrokeProperty, value); }
    public Brush? Fill { get => (Brush?)GetValue(FillProperty); set => SetValue(FillProperty, value); }
    public double StrokeThickness { get => (double)GetValue(StrokeThicknessProperty); set => SetValue(StrokeThicknessProperty, value); }
    public DoubleCollection? StrokeDashArray
    {
        get => (DoubleCollection?)GetValue(StrokeDashArrayProperty);
        set => SetValue(StrokeDashArrayProperty, value);
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        if (GetTemplateChild("PART_Line") is Path path)
            path.Data = _line;
        _startMarker = GetTemplateChild("PART_StartMarker") as Ellipse;
        _endMarker = GetTemplateChild("PART_EndMarker") as Ellipse;
        UpdateGeometry();
    }

    private static void OnAppearanceChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args) =>
        ((CuttingLine)sender).UpdateGeometry();

    private void UpdateGeometry()
    {
        _line.StartPoint = StartPoint;
        _line.EndPoint = EndPoint;
        double radius = Math.Max(0, StrokeThickness * 1.2);
        PlaceMarker(_startMarker, StartPoint, radius);
        PlaceMarker(_endMarker, EndPoint, radius);
    }

    private static void PlaceMarker(Ellipse? marker, Point center, double radius)
    {
        if (marker == null)
            return;
        marker.Width = marker.Height = 2 * radius;
        Canvas.SetLeft(marker, center.X - radius);
        Canvas.SetTop(marker, center.Y - radius);
    }
}

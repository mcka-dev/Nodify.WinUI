using System;
using System.Windows.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;

namespace Nodify;

public abstract partial class BaseConnection
{
    public static readonly DependencyProperty StrokeProperty = DependencyProperty.Register(
        nameof(Stroke), typeof(Brush), typeof(BaseConnection), new PropertyMetadata(null, OnPresentationChanged));
    public static readonly DependencyProperty FillProperty = DependencyProperty.Register(
        nameof(Fill), typeof(Brush), typeof(BaseConnection), new PropertyMetadata(null));
    public static readonly DependencyProperty StrokeThicknessProperty = DependencyProperty.Register(
        nameof(StrokeThickness), typeof(double), typeof(BaseConnection), new PropertyMetadata(1d, OnPresentationChanged));
    public static readonly DependencyProperty StretchProperty = DependencyProperty.Register(
        nameof(Stretch), typeof(Stretch), typeof(BaseConnection), new PropertyMetadata(Stretch.None));
    public static readonly DependencyProperty StrokeDashArrayProperty = DependencyProperty.Register(
        nameof(StrokeDashArray), typeof(DoubleCollection), typeof(BaseConnection), new PropertyMetadata(null));
    public static readonly DependencyProperty StrokeDashOffsetProperty = DependencyProperty.Register(
        nameof(StrokeDashOffset), typeof(double), typeof(BaseConnection), new PropertyMetadata(0d));
    public static readonly DependencyProperty StrokeDashCapProperty = DependencyProperty.Register(
        nameof(StrokeDashCap), typeof(PenLineCap), typeof(BaseConnection), new PropertyMetadata(PenLineCap.Flat));
    public static readonly DependencyProperty StrokeStartLineCapProperty = DependencyProperty.Register(
        nameof(StrokeStartLineCap), typeof(PenLineCap), typeof(BaseConnection), new PropertyMetadata(PenLineCap.Flat));
    public static readonly DependencyProperty StrokeEndLineCapProperty = DependencyProperty.Register(
        nameof(StrokeEndLineCap), typeof(PenLineCap), typeof(BaseConnection), new PropertyMetadata(PenLineCap.Flat));
    public static readonly DependencyProperty StrokeLineJoinProperty = DependencyProperty.Register(
        nameof(StrokeLineJoin), typeof(PenLineJoin), typeof(BaseConnection), new PropertyMetadata(PenLineJoin.Miter));
    public static readonly DependencyProperty StrokeMiterLimitProperty = DependencyProperty.Register(
        nameof(StrokeMiterLimit), typeof(double), typeof(BaseConnection), new PropertyMetadata(10d));
    public static readonly DependencyProperty OutlineBrushProperty = DependencyProperty.Register(
        nameof(OutlineBrush), typeof(Brush), typeof(BaseConnection), new PropertyMetadata(null, OnPresentationChanged));
    public static readonly DependencyProperty OutlineThicknessProperty = DependencyProperty.Register(
        nameof(OutlineThickness), typeof(double), typeof(BaseConnection), new PropertyMetadata(5d, OnPresentationChanged));
    public static readonly DependencyProperty FocusVisualBrushProperty = DependencyProperty.Register(
        nameof(FocusVisualBrush), typeof(Brush), typeof(BaseConnection), new PropertyMetadata(null));
    public static readonly DependencyProperty FocusVisualThicknessProperty = DependencyProperty.Register(
        nameof(FocusVisualThickness), typeof(double), typeof(BaseConnection), new PropertyMetadata(1d, OnPresentationChanged));
    public static readonly DependencyProperty FocusVisualPaddingProperty = DependencyProperty.Register(
        nameof(FocusVisualPadding), typeof(double), typeof(BaseConnection), new PropertyMetadata(1d, OnPresentationChanged));
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        nameof(Text), typeof(string), typeof(BaseConnection), new PropertyMetadata(string.Empty, OnPresentationChanged));
    public static readonly DependencyProperty TextBackgroundProperty = DependencyProperty.Register(
        nameof(TextBackground), typeof(Brush), typeof(BaseConnection), new PropertyMetadata(null, OnPresentationChanged));
    public static readonly DependencyProperty TextPaddingProperty = DependencyProperty.Register(
        nameof(TextPadding), typeof(Thickness), typeof(BaseConnection), new PropertyMetadata(new Thickness(2)));
    public static readonly DependencyProperty TextCornerRadiusProperty = DependencyProperty.Register(
        nameof(TextCornerRadius), typeof(double), typeof(BaseConnection), new PropertyMetadata(0d, OnPresentationChanged));
    public static readonly DependencyProperty SplitCommandProperty = DependencyProperty.Register(
        nameof(SplitCommand), typeof(ICommand), typeof(BaseConnection), new PropertyMetadata(null));
    public static readonly DependencyProperty DisconnectCommandProperty = DependencyProperty.Register(
        nameof(DisconnectCommand), typeof(ICommand), typeof(BaseConnection), new PropertyMetadata(null));
    public static readonly DependencyProperty HasCustomContextMenuProperty = DependencyProperty.Register(
        nameof(HasCustomContextMenu), typeof(bool), typeof(BaseConnection), new PropertyMetadata(false));

    public static readonly DependencyProperty IsSelectableProperty = DependencyProperty.RegisterAttached(
        "IsSelectable", typeof(bool), typeof(BaseConnection), new PropertyMetadata(false));
    public static readonly DependencyProperty IsSelectedProperty = DependencyProperty.RegisterAttached(
        "IsSelected", typeof(bool), typeof(BaseConnection), new PropertyMetadata(false, OnConnectionSelectedChanged));

    public Brush? Stroke
    {
        get => (Brush?)GetValue(StrokeProperty);
        set => SetValue(StrokeProperty, value);
    }

    public Brush? Fill
    {
        get => (Brush?)GetValue(FillProperty);
        set => SetValue(FillProperty, value);
    }

    public double StrokeThickness
    {
        get => (double)GetValue(StrokeThicknessProperty);
        set => SetValue(StrokeThicknessProperty, value);
    }

    public Stretch Stretch
    {
        get => (Stretch)GetValue(StretchProperty);
        set => SetValue(StretchProperty, value);
    }

    public DoubleCollection? StrokeDashArray
    {
        get => (DoubleCollection?)GetValue(StrokeDashArrayProperty);
        set => SetValue(StrokeDashArrayProperty, value);
    }

    public double StrokeDashOffset
    {
        get => (double)GetValue(StrokeDashOffsetProperty);
        set => SetValue(StrokeDashOffsetProperty, value);
    }

    public PenLineCap StrokeDashCap
    {
        get => (PenLineCap)GetValue(StrokeDashCapProperty);
        set => SetValue(StrokeDashCapProperty, value);
    }

    public PenLineCap StrokeStartLineCap
    {
        get => (PenLineCap)GetValue(StrokeStartLineCapProperty);
        set => SetValue(StrokeStartLineCapProperty, value);
    }

    public PenLineCap StrokeEndLineCap
    {
        get => (PenLineCap)GetValue(StrokeEndLineCapProperty);
        set => SetValue(StrokeEndLineCapProperty, value);
    }

    public PenLineJoin StrokeLineJoin
    {
        get => (PenLineJoin)GetValue(StrokeLineJoinProperty);
        set => SetValue(StrokeLineJoinProperty, value);
    }

    public double StrokeMiterLimit
    {
        get => (double)GetValue(StrokeMiterLimitProperty);
        set => SetValue(StrokeMiterLimitProperty, value);
    }

    public Brush? OutlineBrush
    {
        get => (Brush?)GetValue(OutlineBrushProperty);
        set => SetValue(OutlineBrushProperty, value);
    }

    public double OutlineThickness
    {
        get => (double)GetValue(OutlineThicknessProperty);
        set => SetValue(OutlineThicknessProperty, value);
    }

    public Brush? FocusVisualBrush
    {
        get => (Brush?)GetValue(FocusVisualBrushProperty);
        set => SetValue(FocusVisualBrushProperty, value);
    }

    public double FocusVisualThickness
    {
        get => (double)GetValue(FocusVisualThicknessProperty);
        set => SetValue(FocusVisualThicknessProperty, value);
    }

    public double FocusVisualPadding
    {
        get => (double)GetValue(FocusVisualPaddingProperty);
        set => SetValue(FocusVisualPaddingProperty, value);
    }

    public string? Text
    {
        get => (string?)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public Brush? TextBackground
    {
        get => (Brush?)GetValue(TextBackgroundProperty);
        set => SetValue(TextBackgroundProperty, value);
    }

    public Thickness TextPadding
    {
        get => (Thickness)GetValue(TextPaddingProperty);
        set => SetValue(TextPaddingProperty, value);
    }

    public double TextCornerRadius
    {
        get => (double)GetValue(TextCornerRadiusProperty);
        set => SetValue(TextCornerRadiusProperty, value);
    }

    public ICommand? SplitCommand
    {
        get => (ICommand?)GetValue(SplitCommandProperty);
        set => SetValue(SplitCommandProperty, value);
    }

    public ICommand? DisconnectCommand
    {
        get => (ICommand?)GetValue(DisconnectCommandProperty);
        set => SetValue(DisconnectCommandProperty, value);
    }

    public bool HasCustomContextMenu
    {
        get => (bool)GetValue(HasCustomContextMenuProperty);
        set => SetValue(HasCustomContextMenuProperty, value);
    }

    public static bool GetIsSelectable(UIElement element) => (bool)element.GetValue(IsSelectableProperty);

    public static void SetIsSelectable(UIElement element, bool value) => element.SetValue(IsSelectableProperty, value);

    public static bool GetIsSelected(UIElement element) => (bool)element.GetValue(IsSelectedProperty);

    public static void SetIsSelected(UIElement? element, bool value) => element?.SetValue(IsSelectedProperty, value);

    internal double ConnectionOutlineStrokeThickness => Math.Max(0, StrokeThickness + OutlineThickness * 2);

    private static void OnConnectionSelectedChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        if (sender is BaseConnection connection)
        {
            connection.UpdateSelectionVisual();
            connection.Container?.AcceptConnectionSelection((bool)args.NewValue);
        }
    }

    private static void OnPresentationChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
        => ((BaseConnection)sender).UpdatePresentation();

    private void UpdatePresentation()
    {
        if (_outline != null)
        {
            _outline.StrokeThickness = ConnectionOutlineStrokeThickness;
            if (OutlineBrush == null)
                _outline.Data = null;
            else if (_outline.Data == null)
                _outline.Data = PathGeometryCopy.Create(ConnectionGeometry);
        }
        if (_focusOutline != null)
            _focusOutline.StrokeThickness = Math.Max(0, StrokeThickness + FocusVisualPadding * 2 + FocusVisualThickness * 2);
        if (_label != null)
        {
            _label.Visibility = string.IsNullOrEmpty(Text) ? Visibility.Collapsed : Visibility.Visible;
            var radius = new CornerRadius(Math.Max(0, TextCornerRadius));
            if (_labelOutline != null)
            {
                _labelOutline.BorderThickness = OutlineBrush != null && TextBackground != null
                    ? new Thickness(Math.Max(0, OutlineThickness)) : default;
                _labelOutline.CornerRadius = radius;
            }
            if (_labelBackground != null)
                _labelBackground.CornerRadius = radius;
        }
        if (_labelText != null)
            _labelText.Foreground = Foreground ?? Stroke;
        UpdateSelectionVisual();
    }

    private void UpdateSelectionVisual() => Microsoft.UI.Xaml.VisualStateManager.GoToState(
        this, GetIsSelected(this) ? "Selected" : "Unselected", false);
}

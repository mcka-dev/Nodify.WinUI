using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;
using Nodify.Events;
using Nodify.Automation;
using Nodify.Interactivity;
using Windows.Foundation;

namespace Nodify;

/// <summary>Hosts a decorator at a fixed graph coordinate.</summary>
public partial class DecoratorContainer : ContentControl, INodifyCanvasItem, IKeyboardFocusTarget<DecoratorContainer>
{
    public static readonly DependencyProperty LocationProperty = DependencyProperty.Register(
        nameof(Location), typeof(Point), typeof(DecoratorContainer), new PropertyMetadata(default(Point), OnLocationChanged));
    public static readonly DependencyProperty ActualSizeProperty = DependencyProperty.Register(
        nameof(ActualSize), typeof(Size), typeof(DecoratorContainer), new PropertyMetadata(default(Size)));
    public static readonly DependencyProperty ViewportInverseScaleProperty = DependencyProperty.Register(
        nameof(ViewportInverseScale), typeof(Transform), typeof(DecoratorContainer), new PropertyMetadata(null));

    private BindingExpression? _generatedLocationBinding;

    public DecoratorContainer()
    {
        DefaultStyleKey = typeof(DecoratorContainer);
        SizeChanged += (_, args) => ActualSize = args.NewSize;
    }

    public DecoratorContainer(DecoratorsControl parent) : this() => SetOwner(parent);

    public DecoratorsControl? Owner { get; private set; }

    public Point Location
    {
        get => GetValue(LocationProperty) is Point point ? point : default;
        set => SetValue(LocationProperty, value);
    }

    public new Size ActualSize
    {
        get => GetValue(ActualSizeProperty) is Size size ? size : default;
        set => SetValue(ActualSizeProperty, value);
    }

    public Rect Bounds => new(Location, ActualSize);
    DecoratorContainer IKeyboardFocusTarget<DecoratorContainer>.Element => this;

    protected override AutomationPeer OnCreateAutomationPeer() => new DecoratorContainerAutomationPeer(this);

    /// <summary>Keeps the default template at a constant visual size as the viewport zooms.</summary>
    public Transform? ViewportInverseScale => (Transform?)GetValue(ViewportInverseScaleProperty);

    public event EventHandler<DecoratorLocationChangedEventArgs> LocationChanged
    {
        add => AddLocationChangedHandler(this, value);
        remove => RemoveLocationChangedHandler(this, value);
    }

    public static void AddLocationChangedHandler(UIElement target, EventHandler<DecoratorLocationChangedEventArgs> handler, bool handledEventsToo = false) =>
        EditorEventRoute<DecoratorLocationChangedEventArgs>.Add(target, handler, handledEventsToo);

    public static void RemoveLocationChangedHandler(UIElement target, EventHandler<DecoratorLocationChangedEventArgs> handler) =>
        EditorEventRoute<DecoratorLocationChangedEventArgs>.Remove(target, handler);

    internal void SetOwner(DecoratorsControl? owner)
    {
        Owner = owner;
        SetValue(ViewportInverseScaleProperty, owner?.Editor?.DecoratorInverseScale);
    }

    internal void UpdateGeneratedLocationBinding(object? item, string? memberPath)
    {
        if (_generatedLocationBinding != null &&
            ReferenceEquals(_generatedLocationBinding, GetBindingExpression(LocationProperty)))
            ClearValue(LocationProperty);
        _generatedLocationBinding = null;

        if (item == null || string.IsNullOrWhiteSpace(memberPath) ||
            ReadLocalValue(LocationProperty) != DependencyProperty.UnsetValue)
            return;

        SetBinding(LocationProperty, new Binding
        {
            Source = item,
            Path = new PropertyPath(memberPath),
            Mode = BindingMode.TwoWay,
            FallbackValue = default(Point),
            TargetNullValue = default(Point)
        });
        _generatedLocationBinding = GetBindingExpression(LocationProperty);
    }

    private static void OnLocationChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var item = (DecoratorContainer)sender;
        var oldLocation = args.OldValue is Point previous ? previous : default;
        var location = args.NewValue is Point current ? current : default;
        if (oldLocation == location)
            return;
        if (VisualTreeHelper.GetParent(item) is NodifyCanvas panel)
            panel.InvalidateArrange();
        Canvas.SetLeft(item, location.X);
        Canvas.SetTop(item, location.Y);
        item.OnLocationChanged(oldLocation, location);
    }

    /// <summary>Raises the location event along the decorator's visual route.</summary>
    protected void OnLocationChanged() => OnLocationChanged(Location, Location);

    /// <summary>Raises the location event along the decorator's visual route with the changed coordinates.</summary>
    protected virtual void OnLocationChanged(Point oldLocation, Point newLocation) =>
        EditorEventRoute<DecoratorLocationChangedEventArgs>.Raise(this, new(this, oldLocation, newLocation));
}

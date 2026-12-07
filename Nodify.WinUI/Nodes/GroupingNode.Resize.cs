using System;
using System.Windows.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Nodify.Events;
using Windows.Foundation;

namespace Nodify;

public partial class GroupingNode
{
    protected const string ElementResizeThumb = "PART_ResizeThumb";

    public static readonly DependencyProperty CanResizeProperty = DependencyProperty.Register(
        nameof(CanResize), typeof(bool), typeof(GroupingNode), new PropertyMetadata(true, (sender, _) =>
            ((GroupingNode)sender).UpdateResizeThumbVisibility()));
    public static readonly DependencyProperty ResizeThumbTemplateProperty = DependencyProperty.Register(
        nameof(ResizeThumbTemplate), typeof(ControlTemplate), typeof(GroupingNode), new PropertyMetadata(null));
    public static readonly DependencyProperty ResizeStartedCommandProperty = DependencyProperty.Register(
        nameof(ResizeStartedCommand), typeof(ICommand), typeof(GroupingNode), new PropertyMetadata(null));
    public static readonly DependencyProperty ResizeCompletedCommandProperty = DependencyProperty.Register(
        nameof(ResizeCompletedCommand), typeof(ICommand), typeof(GroupingNode), new PropertyMetadata(null));

    private static readonly object ResizeStartedRoute = new();
    private static readonly object ResizeCompletedRoute = new();

    protected Thumb? ResizeThumb { get; private set; }
    private bool _isResizing;
    private double _resizeWidth;
    private double _resizeHeight;

    public bool CanResize
    {
        get => (bool)GetValue(CanResizeProperty);
        set => SetValue(CanResizeProperty, value);
    }

    public ControlTemplate? ResizeThumbTemplate
    {
        get => (ControlTemplate?)GetValue(ResizeThumbTemplateProperty);
        set => SetValue(ResizeThumbTemplateProperty, value);
    }

    public ICommand? ResizeStartedCommand
    {
        get => (ICommand?)GetValue(ResizeStartedCommandProperty);
        set => SetValue(ResizeStartedCommandProperty, value);
    }

    public ICommand? ResizeCompletedCommand
    {
        get => (ICommand?)GetValue(ResizeCompletedCommandProperty);
        set => SetValue(ResizeCompletedCommandProperty, value);
    }

    public event ResizeEventHandler ResizeStarted
    {
        add => AddResizeStartedHandler(this, value);
        remove => RemoveResizeStartedHandler(this, value);
    }

    public event ResizeEventHandler ResizeCompleted
    {
        add => AddResizeCompletedHandler(this, value);
        remove => RemoveResizeCompletedHandler(this, value);
    }

    public static void AddResizeStartedHandler(UIElement target, ResizeEventHandler handler, bool handledEventsToo = false)
        => EditorEventRoute<ResizeEventArgs>.Add(target, handler.Invoke, handledEventsToo, ResizeStartedRoute);

    public static void RemoveResizeStartedHandler(UIElement target, ResizeEventHandler handler)
        => EditorEventRoute<ResizeEventArgs>.Remove(target, handler.Invoke, ResizeStartedRoute);

    public static void AddResizeCompletedHandler(UIElement target, ResizeEventHandler handler, bool handledEventsToo = false)
        => EditorEventRoute<ResizeEventArgs>.Add(target, handler.Invoke, handledEventsToo, ResizeCompletedRoute);

    public static void RemoveResizeCompletedHandler(UIElement target, ResizeEventHandler handler)
        => EditorEventRoute<ResizeEventArgs>.Remove(target, handler.Invoke, ResizeCompletedRoute);

    private void AttachResizeThumb()
    {
        ResizeThumb = GetTemplateChild(ElementResizeThumb) as Thumb;
        if (ResizeThumb is not { } thumb)
            return;

        UpdateResizeThumbVisibility();
        thumb.DragStarted += OnResizeStarted;
        thumb.DragDelta += OnResize;
        thumb.DragCompleted += OnResizeCompleted;
    }

    private void DetachResizeThumb()
    {
        if (ResizeThumb is not { } thumb)
            return;

        thumb.CancelDrag();
        thumb.DragStarted -= OnResizeStarted;
        thumb.DragDelta -= OnResize;
        thumb.DragCompleted -= OnResizeCompleted;
        ResizeThumb = null;
        _isResizing = false;
    }

    private void UpdateResizeThumbVisibility()
    {
        if (ResizeThumb is { } thumb)
        {
            if (!CanResize)
                thumb.CancelDrag();
            thumb.Visibility = CanResize ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    private void OnResizeStarted(object sender, DragStartedEventArgs e)
    {
        if (!CanResize)
            return;

        _isResizing = true;
        _resizeWidth = ActualWidth;
        _resizeHeight = ActualHeight;
        var size = new Size(ActualWidth, ActualHeight);
        ActualSize = size;
        RaiseResizeEvent(ResizeStartedRoute, size, size);
    }

    private void OnResize(object sender, DragDeltaEventArgs e)
    {
        if (!_isResizing || !CanResize || ResizeThumb is not { } thumb)
            return;

        var content = ContentControl?.DesiredSize ?? default;
        double minWidth = Math.Max(Math.Max(MinWidth, thumb.ActualWidth), content.Width);
        double minHeight = Math.Max(MinHeight, (HeaderControl?.ActualHeight ?? 0) + thumb.ActualHeight) + content.Height;
        _resizeWidth = Math.Max(minWidth, _resizeWidth + e.HorizontalChange);
        _resizeHeight = Math.Max(minHeight, _resizeHeight + e.VerticalChange);
        uint cellSize = Editor?.GridCellSize ?? 0;
        Width = Math.Max(minWidth, cellSize == 0 ? _resizeWidth : Math.Truncate(_resizeWidth / cellSize) * cellSize);
        Height = Math.Max(minHeight, cellSize == 0 ? _resizeHeight : Math.Truncate(_resizeHeight / cellSize) * cellSize);
    }

    private void OnResizeCompleted(object sender, DragCompletedEventArgs e)
    {
        if (!_isResizing)
            return;

        _isResizing = false;
        var previousSize = ActualSize;
        UpdateLayout();
        var newSize = new Size(ActualWidth, ActualHeight);
        ActualSize = newSize;
        RaiseResizeEvent(ResizeCompletedRoute, previousSize, newSize);
    }

    private void RaiseResizeEvent(object route, Size previousSize, Size newSize)
    {
        var args = new ResizeEventArgs(previousSize, newSize) { OriginalSource = this };
        EditorEventRoute<ResizeEventArgs>.Raise(this, args, route);
        var command = ReferenceEquals(route, ResizeStartedRoute) ? ResizeStartedCommand : ResizeCompletedCommand;
        if (!args.Handled && command?.CanExecute(newSize) == true)
            command.Execute(newSize);
    }
}

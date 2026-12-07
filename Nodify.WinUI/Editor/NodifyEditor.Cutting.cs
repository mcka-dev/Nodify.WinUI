using System;
using System.Collections.Generic;
using System.Numerics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using System.Windows.Input;
using Windows.Foundation;

namespace Nodify;

[TemplatePart(Name = ElementCuttingLine, Type = typeof(CuttingLine))]
public partial class NodifyEditor
{
    protected const string ElementCuttingLine = "PART_CuttingLine";

    public static readonly DependencyProperty CuttingLineStartProperty = DependencyProperty.Register(
        nameof(CuttingLineStart), typeof(Point), typeof(NodifyEditor), new PropertyMetadata(default(Point)));
    public static readonly DependencyProperty CuttingLineEndProperty = DependencyProperty.Register(
        nameof(CuttingLineEnd), typeof(Point), typeof(NodifyEditor), new PropertyMetadata(default(Point)));
    public static readonly DependencyProperty IsCuttingProperty = DependencyProperty.Register(
        nameof(IsCutting), typeof(bool), typeof(NodifyEditor), new PropertyMetadata(false));
    public static readonly DependencyProperty CuttingLineStyleProperty = DependencyProperty.Register(
        nameof(CuttingLineStyle), typeof(Style), typeof(NodifyEditor), new PropertyMetadata(null));
    public static readonly DependencyProperty CuttingStartedCommandProperty = DependencyProperty.Register(
        nameof(CuttingStartedCommand), typeof(ICommand), typeof(NodifyEditor), new PropertyMetadata(null));
    public static readonly DependencyProperty CuttingCompletedCommandProperty = DependencyProperty.Register(
        nameof(CuttingCompletedCommand), typeof(ICommand), typeof(NodifyEditor), new PropertyMetadata(null));

    public static bool AllowCuttingCancellation { get; set; } = true;
    public static bool EnableCuttingLinePreview { get; set; }

    /// <summary>Exact runtime types whose visuals participate in cutting.</summary>
    public static readonly HashSet<Type> CuttingConnectionTypes =
        [typeof(Connection), typeof(LineConnection), typeof(CircuitConnection), typeof(StepConnection)];

    private List<FrameworkElement>? _cuttingPreview;
    private CuttingLine? _cuttingOverlay;
    private bool _finishingCut;

    public Point CuttingLineStart => (Point)GetValue(CuttingLineStartProperty);
    public Point CuttingLineEnd => (Point)GetValue(CuttingLineEndProperty);
    public bool IsCutting => (bool)GetValue(IsCuttingProperty);

    public Style? CuttingLineStyle
    {
        get => (Style?)GetValue(CuttingLineStyleProperty);
        set => SetValue(CuttingLineStyleProperty, value);
    }

    public ICommand? CuttingStartedCommand
    {
        get => (ICommand?)GetValue(CuttingStartedCommandProperty);
        set => SetValue(CuttingStartedCommandProperty, value);
    }

    public ICommand? CuttingCompletedCommand
    {
        get => (ICommand?)GetValue(CuttingCompletedCommandProperty);
        set => SetValue(CuttingCompletedCommandProperty, value);
    }

    /// <summary>Starts a cutting gesture at the current pointer position in graph coordinates.</summary>
    public void BeginCutting() => BeginCutting(MouseLocation);

    /// <summary>Starts a cutting gesture at a point in graph coordinates.</summary>
    public void BeginCutting(Point location)
    {
        if (IsCutting)
            return;

        SetValue(CuttingLineStartProperty, location);
        SetValue(CuttingLineEndProperty, location);
        SetValue(IsCuttingProperty, true);
        RefreshCuttingLineVisual();
        InvokeCuttingCommand(CuttingStartedCommand);
    }

    /// <summary>Moves the endpoint by a vector in graph coordinates.</summary>
    public void UpdateCuttingLine(Vector2 amount) =>
        UpdateCuttingLine(new Point(CuttingLineEnd.X + amount.X, CuttingLineEnd.Y + amount.Y));

    /// <summary>Sets the current endpoint in graph coordinates and refreshes the optional preview.</summary>
    public void UpdateCuttingLine(Point location)
    {
        if (!IsCutting || _finishingCut)
            return;

        SetValue(CuttingLineEndProperty, location);
        RefreshCuttingLineVisual();
        ResetCuttingPreview();
        if (EnableCuttingLinePreview)
        {
            _cuttingPreview = FindCutConnections();
            foreach (var element in _cuttingPreview)
                CuttingLine.SetIsOverElement(element, true);
        }
    }

    /// <summary>Commits the cut and removes intersecting connections.</summary>
    public void EndCutting() => FinishCutting(remove: true);

    /// <summary>Cancels a cut, or commits it if cancellation is disabled.</summary>
    public void CancelCutting() => FinishCutting(remove: !AllowCuttingCancellation);

    private void AbortCutting() => FinishCutting(remove: false);

    private void FinishCutting(bool remove)
    {
        if (!IsCutting || _finishingCut)
            return;

        _finishingCut = true;
        try
        {
            ResetCuttingPreview();
            if (remove)
            {
                var hits = FindCutConnections();
                if (RemoveConnectionCommand != null)
                {
                    var models = new List<object?>(hits.Count);
                    var owners = new HashSet<ConnectionContainer>();
                    foreach (var connection in hits)
                    {
                        var owner = FindCutOwner(connection);
                        if (owner == null || owners.Add(owner))
                            models.Add(connection.DataContext);
                    }
                    foreach (var model in models)
                        TryRemoveConnection(model);
                }
                else
                {
                    foreach (var connection in hits)
                        if (connection is BaseConnection builtIn)
                            builtIn.Remove();
                }
            }
        }
        finally
        {
            SetValue(IsCuttingProperty, false);
            RefreshCuttingLineVisual();
            _finishingCut = false;
        }
        InvokeCuttingCommand(CuttingCompletedCommand);
    }

    private List<FrameworkElement> FindCutConnections()
    {
        var connections = new List<FrameworkElement>();
        if (ConnectionsHost is { } host)
            AddIntersectingCutConnections(host, connections);
        if (ItemsPanelRoot is Panel items)
            for (int i = items.Children.Count - 1; i >= 0; i--)
                if (items.Children[i] is BaseConnection connection)
                    AddIntersectingCutConnections(connection, connections);
        return connections;
    }

    private void AddIntersectingCutConnections(DependencyObject element, List<FrameworkElement> connections)
    {
        if (element is not FrameworkElement { IsHitTestVisible: true, Visibility: Visibility.Visible } visual)
            return;
        if (CuttingConnectionTypes.Contains(visual.GetType()))
        {
            GeneralTransform fromGraph = ConnectionCoordinateRoot.TransformToVisual(visual);
            Point start = fromGraph.TransformPoint(CuttingLineStart);
            Point end = fromGraph.TransformPoint(CuttingLineEnd);
            bool hit = visual switch
            {
                ICuttingConnection custom => custom.IntersectsCut(start, end),
                BaseConnection builtIn => builtIn.IntersectsCut(start, end),
                _ => ConnectionHitGeometry.IntersectsVisual(visual, start, end)
            };
            if (hit)
                connections.Add(visual);
            return;
        }

        // Walk visible children in topmost-first order, as WPF visual hit testing does.
        int count = VisualTreeHelper.GetChildrenCount(visual);
        if (visual is Panel panel && count > 1 && HasNonDefaultZIndex(panel))
        {
            var order = new (UIElement Visual, int Index, int Z)[count];
            for (int i = 0; i < count; i++)
            {
                var child = (UIElement)VisualTreeHelper.GetChild(panel, i);
                order[i] = (child, i, Canvas.GetZIndex(child));
            }
            Array.Sort(order, static (a, b) => a.Z == b.Z ? b.Index.CompareTo(a.Index) : b.Z.CompareTo(a.Z));
            foreach (var (child, _, _) in order)
                AddIntersectingCutConnections(child, connections);
            return;
        }

        for (int i = count - 1; i >= 0; i--)
            AddIntersectingCutConnections(VisualTreeHelper.GetChild(visual, i), connections);
    }

    private static bool HasNonDefaultZIndex(Panel panel)
    {
        foreach (var child in panel.Children)
            if (Canvas.GetZIndex(child) != 0)
                return true;
        return false;
    }

    private static ConnectionContainer? FindCutOwner(FrameworkElement connection)
    {
        for (var element = VisualTreeHelper.GetParent(connection); element != null; element = VisualTreeHelper.GetParent(element))
            if (element is ConnectionContainer owner)
                return owner;
        return null;
    }

    private void ResetCuttingPreview()
    {
        if (_cuttingPreview is not { } previous)
            return;
        _cuttingPreview = null;
        foreach (var connection in previous)
            CuttingLine.SetIsOverElement(connection, false);
    }

    private void InvokeCuttingCommand(ICommand? command)
    {
        var dataContext = DataContext;
        if (command?.CanExecute(dataContext) == true)
            command.Execute(dataContext);
    }

    private void AttachCuttingLine()
    {
        _cuttingOverlay = GetTemplateChild(ElementCuttingLine) as CuttingLine;
        RefreshCuttingLineVisual();
    }

    private void RefreshCuttingLineVisual()
    {
        if (_cuttingOverlay is not { } overlay)
            return;
        overlay.Visibility = IsCutting ? Visibility.Visible : Visibility.Collapsed;
        if (!IsCutting)
            return;

        var origin = ItemsPanelRoot as Panel;
        var parent = VisualTreeHelper.GetParent(overlay) as UIElement;
        if (origin != null && parent != null)
        {
            var transform = origin.TransformToVisual(parent);
            overlay.StartPoint = transform.TransformPoint(CuttingLineStart);
            overlay.EndPoint = transform.TransformPoint(CuttingLineEnd);
        }
        else
        {
            overlay.StartPoint = ViewportTransform.TransformPoint(CuttingLineStart);
            overlay.EndPoint = ViewportTransform.TransformPoint(CuttingLineEnd);
        }
    }
}

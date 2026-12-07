using System;
using System.Globalization;
using System.Linq;
using System.Windows.Input;
using Windows.Foundation;

namespace Nodify;

/// <summary>Exposes instance-bound commands for a Nodify editor.</summary>
public sealed class EditorCommands
{
    private readonly EditorCommand[] _commands;

    internal EditorCommands(NodifyEditor editor)
    {
        var zoomIn = new EditorCommand(_ => editor.ZoomIn(), () => editor.ViewportZoom < editor.MaxViewportZoom);
        var zoomOut = new EditorCommand(_ => editor.ZoomOut(), () => editor.ViewportZoom > editor.MinViewportZoom);
        var selectAll = new EditorCommand(_ => editor.SelectAll(), () => !editor.IsSelecting && editor.CanSelectMultipleItems);
        var bringIntoView = new EditorCommand(BringIntoViewOrReset, () => !editor.DisablePanning);
        var fitToScreen = new EditorCommand(_ => editor.FitToScreen(), () => editor.Items.Count > 0);
        var align = new EditorCommand(AlignSelection, () => editor.SelectedContainersCount > 1);
        var lockSelection = new EditorCommand(_ => editor.LockSelection(), () => editor.SelectedContainers.Any(container => container.IsDraggable));
        var unlockSelection = new EditorCommand(_ => editor.UnlockSelection(), () => editor.SelectedContainers.Any(container => !container.IsDraggable));
        ZoomIn = zoomIn;
        ZoomOut = zoomOut;
        SelectAll = selectAll;
        BringIntoView = bringIntoView;
        FitToScreen = fitToScreen;
        Align = align;
        LockSelection = lockSelection;
        UnlockSelection = unlockSelection;
        _commands = [zoomIn, zoomOut, selectAll, bringIntoView, fitToScreen, align, lockSelection, unlockSelection];

        void BringIntoViewOrReset(object? parameter)
        {
            if (parameter is Point point)
                editor.BringIntoView(point);
            else if (parameter is string text)
            {
                var parts = text.Split([',', ' ', '\t', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length != 2)
                    throw new FormatException("A point requires two coordinates.");
                editor.BringIntoView(new Point(
                    double.Parse(parts[0], CultureInfo.InvariantCulture), double.Parse(parts[1], CultureInfo.InvariantCulture)));
            }
            else
                editor.ResetViewport();
        }

        void AlignSelection(object? parameter)
        {
            if (parameter is ValueTuple<Alignment, ItemContainer> relative)
                editor.AlignSelection(relative.Item1, relative.Item2);
            else if (parameter is Alignment alignment)
                editor.AlignSelection(alignment);
            else if (parameter is string text && Enum.TryParse<Alignment>(text, true, out var parsed))
                editor.AlignSelection(parsed);
            else
                editor.AlignSelection(Alignment.Top);
        }
    }

    public ICommand ZoomIn { get; }
    public ICommand ZoomOut { get; }
    public ICommand SelectAll { get; }
    public ICommand BringIntoView { get; }
    public ICommand FitToScreen { get; }
    public ICommand Align { get; }
    public ICommand LockSelection { get; }
    public ICommand UnlockSelection { get; }

    internal void Refresh()
    {
        foreach (var command in _commands)
            command.Refresh();
    }
}

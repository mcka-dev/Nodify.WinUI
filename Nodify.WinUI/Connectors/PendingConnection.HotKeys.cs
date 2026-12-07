using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;
using Windows.System;

namespace Nodify;

public partial class PendingConnection
{
    private Canvas? _hotKeyCanvas;
    private readonly List<Connector> _hotKeyTargets = new();

    private void ShowHotKeys(Connector source, bool keyboard)
    {
        HideHotKeys();
        if (Editor is not { } editor || HotKeysDisplayMode == HotKeysDisplayMode.None ||
            (HotKeysDisplayMode == HotKeysDisplayMode.Keyboard && !keyboard))
            return;

        var editorCommand = editor.ConnectionCompletedCommand;
        var command = editorCommand ?? CompletedCommand;
        if (command == null || MaxHotKeys == 0)
            return;

        var possibleTargets = editor.GetConnectorsInViewport()
            .Where(target => command.CanExecute(editorCommand != null ? (source.DataContext, target.DataContext) : target.DataContext))
            .OrderBy(target => SquaredDistance(source.Anchor, target.Anchor))
            .Take((int)Math.Min(MaxHotKeys, 9u));
        _hotKeyTargets.AddRange(possibleTargets);
        RenderHotKeys();
    }

    private void RenderHotKeys()
    {
        if (_hotKeyCanvas is not { } canvas || Editor?.ItemsPanelRoot is not { } host)
            return;

        for (int i = 0; i < _hotKeyTargets.Count; i++)
        {
            var connector = _hotKeyTargets[i];
            var marker = new HotKeyControl { Number = i + 1, DataContext = connector.DataContext };
            var point = connector.Thumb.TransformToVisual(host).TransformPoint(default);
            Canvas.SetLeft(marker, point.X);
            Canvas.SetTop(marker, point.Y);
            canvas.Children.Add(marker);
        }
    }

    private void HideHotKeys()
    {
        _hotKeyTargets.Clear();
        _hotKeyCanvas?.Children.Clear();
    }

    internal bool TryCompleteWithHotKey(VirtualKey key)
    {
        int index = key switch
        {
            >= VirtualKey.Number1 and <= VirtualKey.Number9 => key - VirtualKey.Number1,
            >= VirtualKey.NumberPad1 and <= VirtualKey.NumberPad9 => key - VirtualKey.NumberPad1,
            _ => -1
        };
        if (_sourceConnector is not { IsPendingConnection: true } source ||
            index < 0 || index >= _hotKeyTargets.Count)
            return false;

        var target = _hotKeyTargets[index];
        if (!target.IsLoaded || !target.IsEnabled || !target.IsHitTestVisible || target.Visibility != Visibility.Visible ||
            !ReferenceEquals(target.Editor, Editor))
            return false;
        source.EndConnecting(target);
        return true;
    }

    private static double SquaredDistance(Point a, Point b)
    {
        double x = a.X - b.X;
        double y = a.Y - b.Y;
        return x * x + y * y;
    }
}

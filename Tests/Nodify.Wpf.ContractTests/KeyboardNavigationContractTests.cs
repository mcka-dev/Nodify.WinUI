using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Nodify.Interactivity;
using Xunit;

namespace Nodify.Wpf.ContractTests;

public sealed class KeyboardNavigationContractTests
{
    [Fact]
    public Task RegistersActivatesCyclesAndRemovesApplicationLayers() => StaThread.Run(() =>
    {
        var editor = new NodifyEditor();
        bool autoFocus = NodifyEditor.AutoFocusFirstElement;
        try
        {
            NodifyEditor.AutoFocusFirstElement = true;
            var first = new NavigationLayerProbe(new KeyboardNavigationLayerId());
            var second = new NavigationLayerProbe(new KeyboardNavigationLayerId());
            var observed = new List<KeyboardNavigationLayerId>();
            editor.ActiveNavigationLayerChanged += observed.Add;
            Assert.True(editor.RegisterNavigationLayer(first));
            Assert.False(editor.RegisterNavigationLayer(new NavigationLayerProbe(first.Id)));
            Assert.True(editor.RegisterNavigationLayer(second));
            Assert.True(editor.ActivateNavigationLayer(first.Id));
            Assert.Equal(new[] { "activate", "restore", "Next" }, first.Calls);
            Assert.True(editor.MoveFocus(FocusNavigationDirection.Right));
            Assert.True(editor.ActivateNextNavigationLayer());
            Assert.Same(second, editor.ActiveNavigationLayer);
            Assert.True(editor.RemoveNavigationLayer(second.Id));
            Assert.Same(first, editor.ActiveNavigationLayer);
            Assert.Equal(new[] { first.Id, second.Id, first.Id }, observed);
            Assert.Equal("deactivate", second.Calls[^1]);
        }
        finally
        {
            NodifyEditor.AutoFocusFirstElement = autoFocus;
        }
    });

    [Fact]
    public Task RoutedCommandsActOnExplicitEditorAndRespectAvailability() => StaThread.Run(() =>
    {
        bool autoPan = NodifyEditor.AutoPanOnNodeFocus;
        try
        {
            NodifyEditor.AutoPanOnNodeFocus = false;
            using var source = new HwndSource(new HwndSourceParameters("Nodify commands")
            {
                Width = 400, Height = 240, WindowStyle = 0
            });
            var editor = new NodifyEditor { DisableAutoPanning = true };
            var left = new ItemContainer(editor) { DataContext = new object(), Width = 50, Height = 32, Location = new Point(45, 45), RenderTransform = new TranslateTransform() };
            var right = new ItemContainer(editor) { DataContext = new object(), Width = 50, Height = 32, Location = new Point(95, 55), RenderTransform = new TranslateTransform() };
            editor.Items.Add(left);
            editor.Items.Add(right);
            source.RootVisual = editor;
            editor.UpdateLayout();
            editor.Dispatcher.Invoke(() => { }, DispatcherPriority.Loaded);

            Assert.False(EditorCommands.Align.CanExecute(null, editor));
            Assert.True(EditorCommands.SelectAll.CanExecute(null, editor), "SelectAll availability");
            EditorCommands.SelectAll.Execute(null, editor);
            Assert.True(left.IsSelected, "SelectAll first node");
            Assert.True(right.IsSelected, "SelectAll second node");
            Assert.True(EditorCommands.Align.CanExecute(null, editor), "Align availability");
            EditorCommands.Align.Execute("Top", editor);
            Assert.Equal(left.Location.Y, right.Location.Y);

            Assert.True(EditorCommands.LockSelection.CanExecute(null, editor), "Lock availability");
            EditorCommands.LockSelection.Execute(null, editor);
            Assert.False(left.IsDraggable);
            Assert.False(EditorCommands.LockSelection.CanExecute(null, editor));
            Assert.True(EditorCommands.UnlockSelection.CanExecute(null, editor), "Unlock availability");
            EditorCommands.UnlockSelection.Execute(null, editor);
            Assert.True(left.IsDraggable, "Unlock first node");
            Assert.True(right.IsDraggable, "Unlock second node");

            editor.ViewportZoom = 1;
            Assert.True(EditorCommands.ZoomIn.CanExecute(null, editor), "ZoomIn availability");
            EditorCommands.ZoomIn.Execute(null, editor);
            Assert.True(editor.ViewportZoom > 1, $"ZoomIn changes zoom, actual {editor.ViewportZoom}; DisableZooming={editor.DisableZooming}");
            editor.DisablePanning = true;
            Assert.False(EditorCommands.BringIntoView.CanExecute(new Point(42, 42), editor));
        }
        finally
        {
            NodifyEditor.AutoPanOnNodeFocus = autoPan;
        }
    });
}

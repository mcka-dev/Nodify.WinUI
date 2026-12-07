using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Nodify;
using Nodify.Interactivity;
using Windows.Foundation;
using Windows.Win32.UI.Input.KeyboardAndMouse;
using ItemContainer = Nodify.ItemContainer;

namespace ContractClient;

public sealed partial class ContractView
{
    private async Task VerifyNavigationAndAutomationAsync(Window window, bool nativeInput)
    {
        var editor = new NodifyEditor
        {
            Width = 280,
            Height = 160,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            DisableAutoPanning = true,
            GridCellSize = 10
        };
        var left = new ItemContainer { Width = 78, Height = 32, Location = new Point(12, 12) };
        left.Content = new TextBox { Text = "text", IsTabStop = true };
        AutomationProperties.SetName(left, "Source node");
        var right = new ItemContainer { Width = 64, Height = 32, Location = new Point(120, 27), Content = "Target node" };
        var inner = new NodifyEditor { Width = 72, Height = 40, DisableAutoPanning = true };
        var innerNode = new ItemContainer { Width = 28, Height = 22, Content = "Inside" };
        inner.Items.Add(innerNode);
        var nesting = new ItemContainer { Width = 72, Height = 44, Location = new Point(120, 90), Content = inner, IsTabStop = false };
        editor.Items.Add(left);
        editor.Items.Add(right);
        editor.Items.Add(nesting);
        var line = new Nodify.Connection
        {
            Source = new Point(25, 68), Target = new Point(150, 68), Text = "Flow link",
            SourceOffsetMode = ConnectionOffsetMode.None, TargetOffsetMode = ConnectionOffsetMode.None
        };
        var link = new ConnectionContainer { IsSelectable = true, Content = line };
        var connections = new System.Collections.ObjectModel.ObservableCollection<ConnectionContainer> { link };
        editor.Connections = connections;
        var decorator = new DecoratorContainer { Location = new Point(205, 13), Width = 56, Height = 24, Content = "Tools" };
        AutomationProperties.SetName(decorator, "Graph tools");
        editor.Decorators = new[] { decorator };
        var commandButton = new Button { Content = "Zoom" };
        decorator.Content = commandButton;
        commandButton.SetBinding(Button.CommandProperty, new Binding
        {
            Source = editor,
            Path = new PropertyPath("Commands.ZoomIn"),
            Mode = BindingMode.OneWay
        });

        bool autoPan = NodifyEditor.AutoPanOnNodeFocus;
        bool registerDecorators = NodifyEditor.AutoRegisterDecoratorsLayer;
        bool registerConnections = NodifyEditor.AutoRegisterConnectionsLayer;
        bool autofocus = NodifyEditor.AutoFocusFirstElement;
        bool panDrag = NodifyEditor.PanViewportOnKeyboardDrag;
        NodifyEditor.AutoPanOnNodeFocus = false;
        NodifyEditor.AutoRegisterDecoratorsLayer = true;
        NodifyEditor.AutoRegisterConnectionsLayer = true;
        NodifyEditor.AutoFocusFirstElement = true;
        NodifyEditor.PanViewportOnKeyboardDrag = false;
        bool wasHitTestVisible = Editor.IsHitTestVisible;
        Editor.IsHitTestVisible = false;
        Canvas.SetZIndex(editor, 1);
        Host.Children.Add(editor);
        try
        {
            await WaitForAsync(() => left.IsLoaded && right.IsLoaded && innerNode.IsLoaded && link.IsLoaded && decorator.IsLoaded,
                "Keyboard navigation scene layout");
            Require(editor.Select(layer => layer.Id).SequenceEqual(new[]
            {
                KeyboardNavigationLayerId.Nodes, KeyboardNavigationLayerId.Connections, KeyboardNavigationLayerId.Decorators
            }), "The editor did not register the built-in navigation layers in order.");
            var layerChanges = new List<KeyboardNavigationLayerId>();
            editor.ActiveNavigationLayerChanged += layerChanges.Add;
            Require(left.Focus(FocusState.Programmatic), "The first graph node could not receive focus.");
            Require(editor.MoveFocus(FocusNavigationDirection.Right) && FocusIs(right), "Directional navigation did not find the closest node.");
            Require(editor.MoveFocus(FocusNavigationDirection.Left) && FocusIs(left), "Reversing direction did not restore the previous node.");
            Require(editor.MoveFocus(FocusNavigationDirection.Left) && FocusIs(right), "Directional navigation did not wrap.");
            Require(editor.ActivateNavigationLayer(KeyboardNavigationLayerId.Connections) && FocusIs(link), "Links layer did not focus its first visible connection.");
            Require(editor.ActivateNextNavigationLayer() && FocusIs(decorator), "Next layer did not focus the decorator.");
            Require(editor.ActivateNextNavigationLayer() && FocusIs(right), "Returning to nodes did not restore their previous focus.");
            Require(layerChanges.Contains(KeyboardNavigationLayerId.Decorators), "Layer changes did not notify observers.");

            var editorPeer = FrameworkElementAutomationPeer.CreatePeerForElement(editor);
            var leftPeer = FrameworkElementAutomationPeer.CreatePeerForElement(left);
            var linkPeer = FrameworkElementAutomationPeer.CreatePeerForElement(link);
            var decoratorPeer = FrameworkElementAutomationPeer.CreatePeerForElement(decorator);
            var minimap = new Minimap();
            AutomationProperties.SetName(minimap, "Graph overview");
            var minimapPeer = FrameworkElementAutomationPeer.CreatePeerForElement(minimap);
            var nodesSelection = (ISelectionProvider)editorPeer.GetPattern(PatternInterface.Selection);
            var nodeSelection = (ISelectionItemProvider)leftPeer.GetPattern(PatternInterface.SelectionItem);
            var linkSelection = (ISelectionItemProvider)linkPeer.GetPattern(PatternInterface.SelectionItem);
            Require(editorPeer.GetClassName() == nameof(NodifyEditor) && nodesSelection.CanSelectMultiple &&
                leftPeer.GetName() == "Source node" && linkPeer.GetName() == "Flow link" &&
                decoratorPeer.GetName() == "Graph tools" && decoratorPeer.GetAutomationControlType() == AutomationControlType.Group &&
                minimapPeer.GetName() == "Graph overview" && minimapPeer.GetAutomationControlType() == AutomationControlType.Pane,
                "Automation did not expose graph, node, link, decorator and minimap names/types.");
            nodeSelection.Select();
            Require(nodeSelection.IsSelected && nodesSelection.GetSelection().Length == 1 && nodeSelection.SelectionContainer != null,
                "SelectionItem did not select the model or report its owning editor.");
            linkSelection.Select();
            Require(!left.IsSelected && linkSelection.IsSelected && linkSelection.SelectionContainer != null,
                "Selecting a connection through automation did not move the selection to its own layer.");
            Console.WriteLine("PASS navigation layer order, direction, wrap, focus restoration and UI Automation selection/name patterns");

            editor.UnselectAllConnections();
            var commands = editor.Commands;
            Require(commandButton.Command == commands.ZoomIn && commands.ZoomIn.CanExecute(null) && !commands.Align.CanExecute(null),
                "XAML command binding or initial CanExecute state did not match the editor.");
            int changed = 0;
            commands.Align.CanExecuteChanged += (_, _) => changed++;
            commands.SelectAll.Execute(null);
            Require(left.IsSelected && right.IsSelected && commands.Align.CanExecute(null) && changed > 0,
                "SelectAll did not update models and command state.");
            commands.Align.Execute(new ValueTuple<Alignment, ItemContainer>(Alignment.Top, left));
            Require(right.Location.Y == left.Location.Y, "Align did not use the explicitly targeted node.");
            commands.LockSelection.Execute(null);
            Require(!left.IsDraggable && !commands.LockSelection.CanExecute(null) && commands.UnlockSelection.CanExecute(null),
                "Lock did not update drag state and command availability.");
            commands.UnlockSelection.Execute(null);
            Require(left.IsDraggable && right.IsDraggable, "Unlock did not restore dragging.");
            double zoom = editor.ViewportZoom;
            commands.ZoomIn.Execute(null);
            Require(editor.ViewportZoom > zoom && inner.ViewportZoom == 1, "The command affected the wrong editor.");
            editor.DisablePanning = true;
            Require(!commands.BringIntoView.CanExecute(null), "Disabled panning still allowed the navigation command.");
            editor.DisablePanning = false;
            commands.BringIntoView.Execute(null);
            await WaitForAsync(() => editor.ViewportZoom == 1 && editor.ViewportLocation == default && !editor.IsPanning,
                "Reset command animation and viewport restoration");
            editor.UnselectAll();
            Console.WriteLine("PASS XAML editor commands, availability, selection, alignment, lock/unlock, zoom and reset");

            if (nativeInput)
            {
                var location = NativePointer.ToScreen(window, editor, new Point(235, 70));
                Require(left.Focus(FocusState.Programmatic), "Could not set native keyboard start focus.");
                await NativePointer.PressKeyAsync(window, location, VIRTUAL_KEY.VK_RIGHT, null, () => FocusIs(right), "Node right navigation");
                await NativePointer.PressKeyAsync(window, location, VIRTUAL_KEY.VK_SPACE, null, () => right.IsSelected, "Toggle node selection");
                var origin = right.Location;
                await NativePointer.PressKeyAsync(window, location, VIRTUAL_KEY.VK_RIGHT, VIRTUAL_KEY.VK_CONTROL,
                    () => right.Location.X == origin.X + 10, "Keyboard grid drag");
                await NativePointer.PressKeyAsync(window, location, VIRTUAL_KEY.VK_ESCAPE, null,
                    () => editor.SelectedContainersCount == 0, "Clear node selection");
                await NativePointer.PressKeyAsync(window, location, VIRTUAL_KEY.VK_OEM_6, VIRTUAL_KEY.VK_CONTROL,
                    () => FocusIs(link), "Cycle to connections");
                await NativePointer.PressKeyAsync(window, location, VIRTUAL_KEY.VK_SPACE, null, () => link.IsSelected, "Toggle link selection");
                await NativePointer.PressKeyAsync(window, location, VIRTUAL_KEY.VK_ESCAPE, null, () => !link.IsSelected, "Clear link selection");
                await NativePointer.PressKeyAsync(window, location, VIRTUAL_KEY.VK_OEM_6, VIRTUAL_KEY.VK_CONTROL,
                    () => FocusIs(decorator), "Cycle to decorators");
                connections.Clear();
                await NativePointer.PressKeyAsync(window, location, VIRTUAL_KEY.VK_OEM_6, VIRTUAL_KEY.VK_CONTROL,
                    () => FocusIs(right), "Cycle to remembered node");
                var text = (TextBox)left.Content;
                Require(text.Focus(FocusState.Programmatic), "Could not focus embedded text box.");
                Require(FocusIs(text), "Focus remains outside the embedded TextBox after Focus().");
                var inputTrace = new List<string>();
                editor.AddHandler(UIElement.PreviewKeyDownEvent,
                    new KeyEventHandler((_, args) => RecordKey("preview", args)), handledEventsToo: true);
                editor.AddHandler(UIElement.KeyDownEvent,
                    new KeyEventHandler((_, args) => RecordKey("down", args)), handledEventsToo: true);
                editor.AddHandler(UIElement.KeyUpEvent,
                    new KeyEventHandler((_, args) => RecordKey("up", args)), handledEventsToo: true);
                try
                {
                    await NativePointer.PressKeyAsync(window, location, VIRTUAL_KEY.VK_TAB, VIRTUAL_KEY.VK_CONTROL,
                        () => FocusIs(left), "Return from embedded element to node");
                }
                catch (TimeoutException exception)
                {
                    throw new InvalidOperationException($"Ctrl+Tab focus={FocusManager.GetFocusedElement(editor.XamlRoot)?.GetType().Name}; " +
                        $"{string.Join(", ", inputTrace)}", exception);
                }
                Require(innerNode.Focus(FocusState.Programmatic), "Could not focus the nested editor.");
                await NativePointer.PressKeyAsync(window, location, VIRTUAL_KEY.VK_SPACE, null, () => innerNode.IsSelected, "Nested editor selection");
                Require(editor.SelectedContainersCount == 0 && inner.SelectedContainersCount == 1,
                    "Nested editor input leaked across navigation groups.");
                Console.WriteLine("PASS native arrow navigation, grid drag, selection, layer cycling, embedded focus and nested isolation");

                void RecordKey(string phase, KeyRoutedEventArgs args) =>
                    inputTrace.Add($"{phase} {args.OriginalKey} from {args.OriginalSource?.GetType().Name} " +
                        $"handled={args.Handled}, focus={FocusManager.GetFocusedElement(editor.XamlRoot)?.GetType().Name} " +
                        $"ctrl={Microsoft.UI.Input.InputKeyboardSource.GetKeyStateForCurrentThread(Windows.System.VirtualKey.Control)}");
            }

            bool FocusIs(UIElement target) => ReferenceEquals(FocusManager.GetFocusedElement(editor.XamlRoot), target);
        }
        finally
        {
            Host.Children.Remove(editor);
            Editor.IsHitTestVisible = wasHitTestVisible;
            NodifyEditor.AutoPanOnNodeFocus = autoPan;
            NodifyEditor.AutoRegisterDecoratorsLayer = registerDecorators;
            NodifyEditor.AutoRegisterConnectionsLayer = registerConnections;
            NodifyEditor.AutoFocusFirstElement = autofocus;
            NodifyEditor.PanViewportOnKeyboardDrag = panDrag;
        }
    }
}

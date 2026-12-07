using System.Numerics;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Nodify;
using Nodify.Events;
using Nodify.Interactivity;
using Windows.Foundation;
using Windows.Win32.UI.Input.KeyboardAndMouse;
using ItemContainer = Nodify.ItemContainer;

namespace ContractClient;

public sealed partial class ContractView
{
    private async Task VerifyPendingConnectionsAsync(Window window, bool nativeInput)
    {
        var editor = new NodifyEditor
        {
            Width = 294,
            Height = 146,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            DisableAutoPanning = true,
            UseLayoutRounding = false,
            DataContext = "graph"
        };
        var source = AddPort("source", new Point(20, 20));
        var target = AddPort("target", new Point(100, 40));
        var blocked = AddPort("blocked", new Point(48, 28));
        var second = AddPort("second", new Point(145, 75));
        AddPort("offscreen", new Point(440, 20));
        var node = AddItem(new Border { Width = 30, Height = 34, Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Gray) },
            new Point(180, 34), "node");
        var background = new Point(250, 105);
        var insideNode = new Point(194, 48);
        Nodify.PendingConnection? overlay = null;
        var oldHotKeys = Nodify.PendingConnection.HotKeysDisplayMode;
        uint oldMaxHotKeys = Nodify.PendingConnection.MaxHotKeys;
        bool oldHitTesting = Nodify.PendingConnection.EnableHitTesting;
        bool oldCancellation = Connector.AllowPendingConnectionCancellation;
        bool oldToggle = ConnectorState.EnableToggledConnectingMode;
        var trace = new List<string>();
        PendingConnectionEventArgs? result = null;
        object? editorTarget = null;
        object? localTarget = null;
        bool allowStart = true;
        bool allowLocalStart = true;
        bool allowCompletion = true;
        bool requireEligibleTarget = false;
        source.PendingConnectionStarted += (_, args) =>
        {
            Require(ReferenceEquals(args.OriginalSource, source) && Equals(args.SourceConnector, "source"),
                "The pending start event did not preserve the source control and model.");
            trace.Add("starting");
        };
        source.PendingConnectionCompleted += (_, args) =>
        {
            result = args;
            trace.Add("completing");
        };
        editor.ConnectionStartedCommand = new RelayCommand<object>(_ => trace.Add("editor-start"), _ => allowStart);
        editor.ConnectionCompletedCommand = new RelayCommand<object>(parameter =>
        {
            var pair = ((object?, object?))parameter!;
            Require(Equals(pair.Item1, "source"), "The editor command did not receive the source model.");
            editorTarget = pair.Item2;
            trace.Add("editor-complete");
        }, parameter => allowCompletion && (!requireEligibleTarget ||
            parameter is ValueTuple<object?, object?> pair && pair.Item2 is "target" or "second" or "offscreen"));

        Host.Children.Add(editor);
        try
        {
            await WaitForAsync(() => source.Editor == editor && target.Editor == editor && node.IsLoaded, "Pending connection graph layout");
            overlay = FindVisual<Nodify.PendingConnection>(editor, _ => true);
            overlay.EnablePreview = true;
            overlay.EnableSnapping = true;
            overlay.StartedCommand = new RelayCommand<object>(_ => trace.Add("overlay-start"), _ => allowLocalStart);
            overlay.CompletedCommand = new RelayCommand<object>(parameter =>
            {
                localTarget = parameter;
                trace.Add("overlay-complete");
            });
            source.UpdateAnchor();
            target.UpdateAnchor();
            var nearTarget = new Point(target.Anchor.X + 3, target.Anchor.Y);
            Nodify.PendingConnection.HotKeysDisplayMode = HotKeysDisplayMode.None;

            source.BeginConnecting();
            Require(source.IsPendingConnection && overlay.IsVisible && overlay.SourceAnchor == source.Anchor &&
                Equals(overlay.PreviewTarget, "source"), "The pending overlay did not reflect the started connector.");
            // Move outside the source connector's own snap area.
            source.UpdatePendingConnection(new Vector2(3, 15));
            Require(overlay.TargetAnchor == new Point(source.Anchor.X + 3, source.Anchor.Y + 15),
                "The pending movement offset was not relative to the old endpoint.");
            source.UpdatePendingConnection(nearTarget);
            Require(overlay.TargetAnchor == target.Anchor && Equals(overlay.PreviewTarget, "target") &&
                Nodify.PendingConnection.GetIsOverElement(target),
                $"The pending overlay did not snap or highlight the connector. Pointer={nearTarget}, anchor={target.Anchor}, " +
                $"overlay endpoint={overlay.TargetAnchor}, preview={overlay.PreviewTarget}, hit={overlay.FindConnectionTarget(nearTarget)?.GetType().Name}.");
            Require(FindVisual<FrameworkElement>(target, child => child.Name == "PendingTargetOutline").Visibility == Visibility.Visible,
                "The connector template did not show the selected target.");
            source.EndConnecting();
            Require(Equals(editorTarget, "target") && Equals(localTarget, "target") && Equals(overlay.Target, "target"),
                "The pending completion commands did not receive the two payload forms.");
            Require(trace.SequenceEqual(new[] { "starting", "editor-start", "overlay-start", "completing", "editor-complete", "overlay-complete" }),
                $"Connection command order: {string.Join(", ", trace)}");
            CheckClean();

            Require(source.FindConnectionTarget(background) == null, "A connector-only operation selected the background.");
            source.BeginConnecting();
            source.UpdatePendingConnection(background);
            source.EndConnecting();
            Require(editorTarget == null && localTarget == null, "Completing on an empty canvas must pass null.");
            overlay.AllowOnlyConnectors = false;
            Require(source.FindConnectionTarget(insideNode) == node && overlay.FindConnectionTarget(background) == editor,
                "Node and editor fallback targets did not resolve.");
            source.BeginConnecting();
            source.UpdatePendingConnection(insideNode);
            Require(Nodify.PendingConnection.GetIsOverElement(node), "The container preview was not highlighted.");
            source.EndConnecting();
            Require(Equals(localTarget, "node") && !Nodify.PendingConnection.GetIsOverElement(node), "Container target or cleanup differed.");
            source.BeginConnecting();
            source.UpdatePendingConnection(background);
            source.EndConnecting();
            Require(Equals(localTarget, "graph"), "The fallback editor DataContext was not used for a permitted background target.");
            overlay.AllowOnlyConnectors = true;

            Nodify.PendingConnection.EnableHitTesting = false;
            source.BeginConnecting();
            source.UpdatePendingConnection(nearTarget);
            Require(overlay.TargetAnchor == nearTarget && Equals(overlay.PreviewTarget, "source") &&
                !Nodify.PendingConnection.GetIsOverElement(target), "Disabling preview hit testing changed completion target resolution.");
            source.EndConnecting();
            Require(Equals(localTarget, "target"), "Final hit testing was incorrectly disabled.");
            Nodify.PendingConnection.EnableHitTesting = true;

            source.BeginConnecting();
            source.UpdatePendingConnection(nearTarget);
            source.CancelConnecting();
            Require(result?.Canceled == true && overlay.Target == null, "Cancellation incorrectly completed the pending connection.");
            CheckClean();
            Connector.AllowPendingConnectionCancellation = false;
            source.BeginConnecting();
            source.UpdatePendingConnection(nearTarget);
            source.CancelConnecting();
            Require(result?.Canceled == false && Equals(localTarget, "target"), "Disabled cancellation did not commit the pending target.");
            Connector.AllowPendingConnectionCancellation = true;
            CheckClean();

            trace.Clear();
            allowCompletion = false;
            source.BeginConnecting();
            source.EndConnecting(target);
            Require(trace.Contains("overlay-complete") && !trace.Contains("editor-complete"), "Completion CanExecute branches were conflated.");
            allowCompletion = true;
            trace.Clear();
            allowStart = false;
            source.BeginConnecting();
            Require(trace.SequenceEqual(new[] { "starting" }), "Editor rejection did not stop the overlay start command.");
            CheckClean();
            allowStart = true;
            allowLocalStart = false;
            source.BeginConnecting();
            CheckClean();
            allowLocalStart = true;

            int editorDisconnects = 0, localDisconnects = 0;
            bool editorTakesDisconnect = true;
            editor.DisconnectConnectorCommand = new RelayCommand<object>(parameter =>
            {
                Require(Equals(parameter, "source"), "The editor disconnect command received the wrong model.");
                editorDisconnects++;
            }, _ => editorTakesDisconnect);
            source.DisconnectCommand = new RelayCommand<object>(_ => localDisconnects++);
            source.RemoveConnections();
            editorTakesDisconnect = false;
            source.RemoveConnections();
            Require(editorDisconnects == 1 && localDisconnects == 1, "Disconnect routing did not respect handling and command availability.");
            Console.WriteLine("PASS pending connection commands, veto, connector/node/background targeting, preview, snap and cancellation");

            if (nativeInput)
            {
                var from = NativePointer.ToScreen(window, source, new Point(10, 10));
                var to = NativePointer.ToScreen(window, target, new Point(10, 10));
                requireEligibleTarget = true;
                Nodify.PendingConnection.HotKeysDisplayMode = HotKeysDisplayMode.All;
                Nodify.PendingConnection.MaxHotKeys = 1;
                await NativePointer.DragAsync(window, from, to, false, () => source.IsPendingConnection,
                    () => Equals(overlay.PreviewTarget, "target"), () =>
                    {
                        CheckHotKeys("target");
                        return Task.CompletedTask;
                    });
                CheckClean();
                Require(Equals(editorTarget, "target"), "The captured native pointer ended on the wrong port.");

                Nodify.PendingConnection.HotKeysDisplayMode = HotKeysDisplayMode.Keyboard;
                await NativePointer.DragAsync(window, from, to, false, () => source.IsPendingConnection,
                    () => Equals(overlay.PreviewTarget, "target"), async () =>
                    {
                        CheckHotKeys();
                        await NativePointer.PressKeyAsync(window, to, VIRTUAL_KEY.VK_ESCAPE, null,
                            () => !source.IsPendingConnection, "Cancel pending connection by Escape");
                    });
                Require(result?.Canceled == true, "Escape did not cancel.");
                CheckClean();

                Connector.AllowPendingConnectionCancellation = false;
                await NativePointer.DragAsync(window, from, to, false, () => source.IsPendingConnection,
                    () => Equals(overlay.PreviewTarget, "target"), () =>
                        NativePointer.PressKeyAsync(window, to, VIRTUAL_KEY.VK_ESCAPE, null,
                            () => source.IsPendingConnection, "Ignore Escape while connection cancellation is disabled"));
                Require(result?.Canceled == false && Equals(editorTarget, "target"),
                    "A gesture with cancellation disabled did not complete when the pointer was released.");
                Connector.AllowPendingConnectionCancellation = true;
                CheckClean();

                ConnectorState.EnableToggledConnectingMode = true;
                await NativePointer.TogglePanAsync(window, from, to,
                    () => WaitForAsync(() => source.IsPendingConnection, "Toggle connection stayed visible after the first click"),
                    () => WaitForAsync(() => Equals(overlay.PreviewTarget, "target"), "Toggle connection follows the hovering pointer"),
                    () => WaitForAsync(() => !source.IsPendingConnection, "Toggle connection completes on the second click"),
                    middleButton: false);
                ConnectorState.EnableToggledConnectingMode = false;
                Require(result?.Canceled == false && Equals(editorTarget, "target"), "The toggle committed the wrong target.");
                CheckClean();

                Require(source.Focus(FocusState.Keyboard), "Could not focus the source connector for keyboard start.");
                Nodify.PendingConnection.MaxHotKeys = 2;
                await CompleteWithKeyAsync((VIRTUAL_KEY)0x31, "target");
                await CompleteWithKeyAsync(VIRTUAL_KEY.VK_NUMPAD2, "second");
                await NativePointer.PressKeyAsync(window, from, VIRTUAL_KEY.VK_DELETE, null,
                    () => localDisconnects == 2, "Disconnect the focused port by Delete");
                Require(!Nodify.PendingConnection.GetIsOverElement(blocked) && !Nodify.PendingConnection.GetIsOverElement(second),
                    "The keyboard operation left a target highlight.");
                Console.WriteLine("PASS native connection drag capture, cancellation flags, toggled linking, hotkey modes, digit row, numpad and Delete");

                async Task CompleteWithKeyAsync(VIRTUAL_KEY key, string expected)
                {
                    editorTarget = null;
                    await NativePointer.PressKeyAsync(window, from, VIRTUAL_KEY.VK_SPACE, null,
                        () => Equals(editorTarget, expected) && !source.IsPendingConnection, "Keyboard connection completion",
                        beforeKeyRelease: async () =>
                        {
                            await WaitForAsync(() => source.IsPendingConnection, "Hold Space to start a connection");
                            CheckHotKeys("target", "second");
                            await NativePointer.PressKeyAsync(window, from, key, null,
                                () => Equals(editorTarget, expected), "Choose the requested connector number");
                        });
                    CheckClean();
                }
            }

            source.BeginConnecting();
            var containingItem = source.Container!;
            containingItem.Content = null;
            await WaitForAsync(() => source.Container == null && !source.IsPendingConnection && !overlay.IsVisible,
                "Removing the pending source clears the session");
            CheckClean();

            void CheckClean()
            {
                Require(!source.IsPendingConnection && !overlay.IsVisible && overlay.PreviewTarget == null &&
                    !Nodify.PendingConnection.GetIsOverElement(target) && (source.PointerCaptures?.Count ?? 0) == 0,
                    "The operation left a pending state, overlay preview or pointer capture.");
            }

            void CheckHotKeys(params string[] expected)
            {
                var hotKeys = FindVisual<Canvas>(overlay, element => element.Name == "PART_HotKeys");
                var markers = hotKeys.Children.OfType<HotKeyControl>().ToArray();
                Require(!overlay.IsHitTestVisible && markers.Length == expected.Length, $"Expected {expected.Length} marker(s), got {markers.Length}.");
                for (int i = 0; i < markers.Length; i++)
                    Require(markers[i].Number == i + 1 && Equals(markers[i].DataContext, expected[i]) && !markers[i].IsHitTestVisible,
                        "A pending hotkey was assigned to the wrong visible eligible connector.");
            }
        }
        finally
        {
            source.CancelConnecting();
            Nodify.PendingConnection.HotKeysDisplayMode = oldHotKeys;
            Nodify.PendingConnection.MaxHotKeys = oldMaxHotKeys;
            Nodify.PendingConnection.EnableHitTesting = oldHitTesting;
            Connector.AllowPendingConnectionCancellation = oldCancellation;
            ConnectorState.EnableToggledConnectingMode = oldToggle;
            Host.Children.Remove(editor);
        }

        Connector AddPort(string context, Point location)
        {
            var port = new Connector { Width = 20, Height = 20, DataContext = context, IsConnected = true };
            AddItem(port, location);
            return port;
        }

        ItemContainer AddItem(FrameworkElement content, Point location, object? context = null)
        {
            var container = new ItemContainer { Content = content, Location = location, DataContext = context };
            editor.Items.Add(container);
            return container;
        }
    }
}

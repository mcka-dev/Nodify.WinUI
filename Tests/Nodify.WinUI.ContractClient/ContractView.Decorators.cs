using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Nodify;
using Nodify.Events;
using Windows.Foundation;
using Windows.Win32.UI.Input.KeyboardAndMouse;
using ItemContainer = Nodify.ItemContainer;
using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace ContractClient;

public sealed partial class ContractView
{
    private async Task VerifyDecoratorsAsync(Window window, bool nativeInput)
    {
        var toolbarModel = new NodeViewModel { Location = new Point(12, 20) };
        var cursorModel = new NodeViewModel { Location = new Point(-18, -12) };
        var source = new ObservableCollection<object> { toolbarModel };
        var explicitDecorator = new DecoratorContainer
        {
            Location = new Point(140, 54),
            Width = 22,
            Height = 14,
            Content = toolbarModel
        };
        var node = new ItemContainer { Location = new Point(10, 20), Width = 48, Height = 28, IsTabStop = true };
        var toolbarTemplate = (DataTemplate)Resources["ShapeToolbarDecoratorTemplate"];
        var cursorTemplate = (DataTemplate)Resources["UserCursorDecoratorTemplate"];
        var selector = new DecoratorProbeTemplateSelector(toolbarModel, toolbarTemplate, cursorTemplate);
        explicitDecorator.ContentTemplateSelector = new DecoratorProbeTemplateSelector(toolbarModel, cursorTemplate, toolbarTemplate);
        var editor = new NodifyEditor
        {
            Width = 300,
            Height = 160,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            UseLayoutRounding = false,
            Decorators = source,
            DecoratorTemplate = toolbarTemplate,
            DecoratorContainerStyle = (Style)Resources["ShapeDecoratorContainerStyle"],
            DecoratorLocationMemberPath = nameof(NodeViewModel.Location),
            DisableAutoPanning = true,
            MaxViewportZoom = 4
        };
        editor.Items.Add(node);
        Host.Children.Add(editor);
        bool autoPan = NodifyEditor.AutoPanOnNodeFocus;
        bool autoRegister = NodifyEditor.AutoRegisterDecoratorsLayer;
        bool autoFocusFirst = NodifyEditor.AutoFocusFirstElement;
        NodifyEditor.AutoPanOnNodeFocus = false;
        NodifyEditor.AutoRegisterDecoratorsLayer = true;
        try
        {
            await WaitForAsync(() => editor.DecoratorsHost?.ContainerFromItem(toolbarModel) is DecoratorContainer { ActualSize.Width: 70 },
                "Decorator template, style and initial layout");
            var decorators = editor.DecoratorsHost!;
            var fromTemplate = (DecoratorContainer)decorators.ContainerFromItem(toolbarModel);
            Require(fromTemplate.Location == toolbarModel.Location && fromTemplate.Bounds == new Rect(12, 20, 70, 24) && fromTemplate.FontSize == 18,
                "The explicit decorator template or Location style did not apply.");
            var fromTemplateButton = FindVisual<Button>(fromTemplate, _ => true);
            await WaitForAsync(() => fromTemplateButton.IsLoaded, "Loaded explicit decorator button");
            Require(Equals(fromTemplateButton.Content, "Change color"), "The explicit template did not provide the shape color action.");
            Require(ReferenceEquals(fromTemplate.Content, toolbarModel) && ReferenceEquals(fromTemplateButton.DataContext, toolbarModel),
                $"The explicit template received container content {fromTemplate.Content?.GetType().FullName ?? "(null)"} and data context {fromTemplateButton.DataContext?.GetType().FullName ?? "(null)"}.");
            Console.WriteLine("PASS explicit toolbar decorator template and style");

            editor.DecoratorTemplate = null;
            editor.DecoratorTemplateSelector = selector;
            source = new ObservableCollection<object> { toolbarModel, cursorModel, explicitDecorator };
            editor.Decorators = source;
            await WaitForAsync(() => decorators.ContainerFromItem(cursorModel) is DecoratorContainer { ActualSize.Width: 12 } &&
                ReferenceEquals(decorators.ContainerFromItem(explicitDecorator), explicitDecorator) &&
                editor.DecoratorsExtent == new Rect(-18, -12, 180, 80), "Decorator selector, own container and independent extent");
            var toolbar = (DecoratorContainer)decorators.ContainerFromItem(toolbarModel);
            var cursor = (DecoratorContainer)decorators.ContainerFromItem(cursorModel);
            Require(toolbar.ActualSize == new Size(70, 24),
                $"The selector did not apply the toolbar template. Reported size is {toolbar.ActualSize}.");
            var swatch = FindVisual<Button>(toolbar, _ => true);
            Require(Equals(swatch.Content, "Change color"), "The selector did not provide the shape color action.");
            Require(!FindVisual<Path>(cursor, _ => true).IsHitTestVisible, "The cursor became interactive.");
            Require(!FindVisual<Path>(explicitDecorator, _ => true).IsHitTestVisible, "The own container did not use its content template selector.");
            Require(toolbar.Owner == decorators && explicitDecorator.Owner == decorators && decorators.Editor == editor &&
                editor.ItemsExtent == new Rect(10, 20, 48, 28), "The decorator containers were mixed into the node layer.");
            CheckTransparentOverlay();

            var changes = new List<(string Target, DecoratorLocationChangedEventArgs Args)>();
            toolbar.LocationChanged += (_, args) => changes.Add(("toolbar", args));
            DecoratorContainer.AddLocationChangedHandler(editor, (_, args) =>
            {
                changes.Add(("editor", args));
                args.Handled = true;
            });
            DecoratorContainer.AddLocationChangedHandler(editor, (_, args) => changes.Add(("skipped", args)));
            DecoratorContainer.AddLocationChangedHandler(editor, (_, args) => changes.Add(("observer", args)), true);
            toolbarModel.Location = new Point(16, 22);
            await WaitForAsync(() => toolbar.Location == toolbarModel.Location, "Decorator Location from model");
            string[] route = ["toolbar", "editor", "observer"];
            Require(changes.Select(change => change.Target).SequenceEqual(route) &&
                changes.All(change => ReferenceEquals(change.Args.OriginalSource, toolbar) &&
                    change.Args.OldLocation == new Point(12, 20) && change.Args.NewLocation == new Point(16, 22)),
                "The routed decorator location event had an incorrect route, source or coordinates.");
            toolbar.Location = new Point(12, 20);
            await WaitForAsync(() => toolbarModel.Location == toolbar.Location, "Decorator Location to model");
            explicitDecorator.Width = 32;
            await WaitForAsync(() => explicitDecorator.ActualSize == new Size(32, 14) && editor.DecoratorsExtent == new Rect(-18, -12, 190, 80),
                "Decorator bounds after resize");

            editor.ViewportZoom = 2;
            editor.ViewportLocation = new Point(-24, -16);
            editor.UpdateLayout();
            var transform = swatch.TransformToVisual(editor);
            CheckPoint(transform.TransformPoint(default), 72, 72, "Zoomed decorator anchor", 1);
            CheckPoint(transform.TransformPoint(new Point(70, 24)), 142, 96, "Unscaled toolbar content", 1);
            editor.FitToScreen(editor.DecoratorsExtent);
            CheckPoint(editor.GetLocationInsideEditor(new Point(150, 80), editor), 77, 28, "Fit decorators around their graph extent", 1);
            editor.FitToScreen();
            CheckPoint(editor.GetLocationInsideEditor(new Point(150, 80), editor), 34, 34, "Default fit still uses nodes", 1);
            editor.FitToScreen(editor.DecoratorsExtent);
            Console.WriteLine("PASS Shapes decorators source, template, selector, style, routed location, constant visual size and fit bounds");

            Require(node.Focus(FocusState.Programmatic), "Node could not receive focus before switching layers.");
            NodifyEditor.AutoFocusFirstElement = false;
            Require(!editor.ActivateDecoratorsLayer() && ReferenceEquals(FocusManager.GetFocusedElement(editor.XamlRoot), node),
                "The decorator layer ignored the opt-out of automatic initial focus.");
            NodifyEditor.AutoFocusFirstElement = true;
            Require(editor.ActivateDecoratorsLayer() && ReferenceEquals(FocusManager.GetFocusedElement(editor.XamlRoot), toolbar),
                "The visible toolbar did not receive focus when activating the layer.");
            Require(swatch.Focus(FocusState.Programmatic), "The color button could not receive focus.");
            await WaitForAsync(() => decorators.LastFocusedElement == swatch, "Remember the exact focused decorator child");
            Require(editor.RestoreFocusFromDecoratorsLayer() && ReferenceEquals(FocusManager.GetFocusedElement(editor.XamlRoot), node),
                "Switching back did not restore the node focus.");
            Require(editor.ActivateDecoratorsLayer() && ReferenceEquals(FocusManager.GetFocusedElement(editor.XamlRoot), swatch),
                "Switching back to decorators lost the color button focus.");

            if (nativeInput)
            {
                var location = NativePointer.ToScreen(window, swatch, new Point(12, 8));
                int invocations = 0;
                swatch.Command = new RelayCommand(() => invocations++);
                await NativePointer.ClickAsync(window, location, false, false, () => invocations == 1);
                Require(!editor.IsSelecting && !node.IsSelected, "The overlay click triggered canvas selection.");
                await NativePointer.PressKeyAsync(window, location, VIRTUAL_KEY.VK_OEM_4, VIRTUAL_KEY.VK_CONTROL,
                    () => ReferenceEquals(FocusManager.GetFocusedElement(editor.XamlRoot), node), "Ctrl+[ restores the node layer");
                await NativePointer.PressKeyAsync(window, location, VIRTUAL_KEY.VK_OEM_6, VIRTUAL_KEY.VK_CONTROL,
                    () => ReferenceEquals(FocusManager.GetFocusedElement(editor.XamlRoot), swatch), "Ctrl+] restores the decorator layer");
                await NativePointer.PressKeyAsync(window, location, VIRTUAL_KEY.VK_TAB, VIRTUAL_KEY.VK_CONTROL,
                    () => ReferenceEquals(FocusManager.GetFocusedElement(editor.XamlRoot), toolbar), "Ctrl+Tab focuses the decorator container");
                await NativePointer.PressKeyAsync(window, location, VIRTUAL_KEY.VK_RIGHT, null,
                    () => ReferenceEquals(FocusManager.GetFocusedElement(editor.XamlRoot), explicitDecorator), "Right arrow navigates within decorators");
            }

            source.Clear();
            await WaitForAsync(() => editor.DecoratorsExtent == default && explicitDecorator.Owner == null, "Cleared decorator source and extent");
            Require(editor.ItemsExtent == new Rect(10, 20, 48, 28) && !editor.ActivateDecoratorsLayer(),
                "Clearing decorators affected the graph nodes or left a focus target.");
            CheckTransparentOverlay();
            Console.WriteLine(nativeInput
                ? "PASS Shapes native color action, layer shortcuts, directional navigation, restoration and removal"
                : "PASS Shapes focus layer activation, child restoration and removal");

            void CheckTransparentOverlay()
            {
                var blankArea = editor.TransformToVisual(window.Content).TransformPoint(new Point(280, 145));
                var hits = VisualTreeHelper.FindElementsInHostCoordinates(blankArea, editor);
                Require(!hits.Any(element => ReferenceEquals(element, decorators) ||
                    ReferenceEquals(element, decorators.ItemsPanelRoot)),
                    "The decorator layer intercepted pointer input outside its items.");
            }
        }
        finally
        {
            NodifyEditor.AutoRegisterDecoratorsLayer = autoRegister;
            NodifyEditor.AutoPanOnNodeFocus = autoPan;
            NodifyEditor.AutoFocusFirstElement = autoFocusFirst;
            Host.Children.Remove(editor);
        }
    }
}

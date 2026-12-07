using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Nodify;
using Windows.UI;
using Windows.UI.ViewManagement;
using ItemContainer = Nodify.ItemContainer;

namespace ContractClient;

public sealed partial class ContractView
{
    private async Task VerifyThemesAsync()
    {
        var light = LoadTheme("Palettes/Light");
        var dark = LoadTheme("Palettes/Dark");
        var nodify = LoadTheme("Palettes/Nodify");
        var contrast = LoadTheme("Palettes/HighContrast");
        string[] paletteKeys =
        [
            "NodifyEditor.BackgroundColor", "NodifyEditor.ForegroundBrush", "NodifyEditor.FocusVisualBrush",
            "NodifyEditor.SelectionRectangleStrokeBrush", "ItemContainer.SelectedBrush", "ItemContainer.HighlightBrush",
            "Node.HeaderBrush", "StateNode.HighlightBrush", "GroupingNode.BackgroundBrush", "KnotNode.BorderBrush",
            "Connector.BorderBrush", "NodeInput.ForegroundBrush", "NodeOutput.ForegroundBrush", "Connection.StrokeBrush",
            "LineConnection.StrokeBrush", "CircuitConnection.StrokeBrush", "StepConnection.StrokeBrush",
            "PendingConnection.BackgroundBrush", "HotKey.BorderBrush", "Minimap.BackgroundBrush",
            "Minimap.ViewportStrokeBrush", "MinimapItem.BackgroundBrush"
        ];
        foreach (var palette in new[] { light, dark, nodify, contrast })
        {
            foreach (string key in paletteKeys)
                Require(palette.ContainsKey(key), $"Missing palette key {key} in {palette.Source}.");
        }

        var controls = LoadTheme("Controls");
        string[] styleKeys =
        [
            "Nodify.NodifyEditorStyle", "Nodify.NodeStyle", "Nodify.ItemContainerStyle", "Nodify.ConnectorStyle",
            "Nodify.GroupingNodeStyle", "Nodify.StateNodeStyle", "Nodify.KnotNodeStyle", "Nodify.NodeInputStyle",
            "Nodify.NodeOutputStyle", "Nodify.ConnectionStyle", "Nodify.LineConnectionStyle",
            "Nodify.CircuitConnectionStyle", "Nodify.StepConnectionStyle", "Nodify.PendingConnectionStyle",
            "Nodify.CuttingLineStyle", "Nodify.DecoratorContainerStyle", "Nodify.HotKeyControlStyle",
            "Nodify.MinimapStyle", "Nodify.MinimapItemStyle", "NodifyEditor.SelectionRectangleStyle",
            "NodifyEditor.PushedAreaStyle", "Minimap.ViewportStyle", "EditorFocusVisualStyle"
        ];
        foreach (string key in styleKeys)
            Require(controls[key] is Style, $"Expected a Style at {key}.");
        Require(controls["DefaultResizeThumbTemplate"] is ControlTemplate &&
            controls["ConnectionTemplate"] is DataTemplate && controls["PendingConnectionTemplate"] is DataTemplate,
            "Compatibility template keys no longer resolve to templates.");

        var scene = new Grid { RequestedTheme = ElementTheme.Light, Width = 260, Height = 145 };
        var node = new Node { Header = "Theme", Content = "Body", Width = 90, Height = 55 };
        var item = new ItemContainer { Content = node };
        var editor = new NodifyEditor();
        editor.Items.Add(item);
        scene.Children.Add(editor);
        Host.Children.Add(scene);
        try
        {
            await WaitForAsync(() => node.IsLoaded && editor.IsLoaded, "Theme contract layout");
            if (!new AccessibilitySettings().HighContrast)
            {
                await AwaitColors(light, "Default light palette");
                scene.RequestedTheme = ElementTheme.Dark;
                await AwaitColors(dark, "Live default dark palette");
            }
            else
            {
                await AwaitColors(contrast, "System contrast palette");
            }
        }
        finally
        {
            Host.Children.Remove(scene);
        }
        Console.WriteLine("PASS default theme palettes, contrast resources, style keys and live RequestedTheme");

        var contrastScene = new Grid { Width = 260, Height = 145 };
        contrastScene.Resources.MergedDictionaries.Add(contrast);
        var contrastEditor = new NodifyEditor();
        var selected = new ItemContainer { Width = 40, Height = 30, IsSelected = true };
        contrastEditor.Items.Add(selected);
        contrastScene.Children.Add(contrastEditor);
        Host.Children.Add(contrastScene);
        try
        {
            await WaitForAsync(() => selected.IsLoaded, "Contrast resource test layout");
            var selection = FindVisual<Border>(selected, border => border.Name == "SelectionOutline");
            Color systemHighlight = new UISettings().UIElementColor(UIElementType.Highlight);
            Require(contrastEditor.FocusVisualPrimaryBrush is SolidColorBrush focus && focus.Color == systemHighlight &&
                contrastEditor.FocusVisualPrimaryThickness.Left > 0 && selection.Visibility == Visibility.Visible &&
                selection.BorderBrush is SolidColorBrush selectedBrush && selectedBrush.Color == systemHighlight,
                "The local contrast palette did not use the system highlight for focus and selection.");
        }
        finally
        {
            Host.Children.Remove(contrastScene);
        }
        Console.WriteLine("PASS contrast focus and selection use the system highlight color");

        var branded = new Grid { RequestedTheme = ElementTheme.Light, Width = 260, Height = 145 };
        var themedNode = new Node { Header = "Overridden nodes" };
        var brandedPalette = LoadTheme("Nodify");
        var highContrastEnabled = new AccessibilitySettings().HighContrast;
        var originalBackground = ((SolidColorBrush)nodify["NodifyEditor.BackgroundBrush"]).Color;
        if (!highContrastEnabled)
            Require(brandedPalette["NodifyEditor.BackgroundBrush"] is SolidColorBrush brandedBackground &&
                brandedBackground.Color == originalBackground,
                "The theme entry point's merge order hid the Nodify palette.");

        branded.Resources.MergedDictionaries.Add(brandedPalette);
        var localOverride = Color.FromArgb(255, 12, 144, 182);
        branded.Resources["Node.HeaderBrush"] = new SolidColorBrush(localOverride);
        var inherited = new Style(typeof(Node)) { BasedOn = (Style)controls["Nodify.NodeStyle"] };
        inherited.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(8)));
        try
        {
            var where = new NodifyEditor();
            themedNode.Style = inherited;
            where.Items.Add(new ItemContainer { Content = themedNode });
            branded.Children.Add(where);
            Host.Children.Add(branded);
            await WaitForAsync(() => themedNode.IsLoaded, "Themed BasedOn node layout");
            if (!highContrastEnabled)
                Require(where.Background is SolidColorBrush surface && surface.Color == originalBackground,
                    $"Scoped Nodify palette expected {originalBackground}, editor has {where.Background}.");
            await WaitForAsync(() => themedNode.HeaderBrush is SolidColorBrush brush && brush.Color == localOverride,
                "Local brush overrides the scoped Nodify palette");
            Require(themedNode.Padding == new Thickness(8) && themedNode.Template != null,
                "BasedOn style lost the default node template.");
        }
        finally
        {
            Host.Children.Remove(branded);
        }
        Console.WriteLine("PASS scoped Nodify palette, local resource precedence and consumer BasedOn");

        Task AwaitColors(ResourceDictionary expected, string description)
        {
            var background = ((SolidColorBrush)expected["NodifyEditor.BackgroundBrush"]).Color;
            var header = ((SolidColorBrush)expected["Node.HeaderBrush"]).Color;
            return WaitForAsync(() => editor.Background is SolidColorBrush surface && surface.Color == background &&
                node.HeaderBrush is SolidColorBrush nodeHeader && nodeHeader.Color == header, description);
        }
    }

    internal async Task VerifyApplicationThemeAsync()
    {
        await WaitForAsync(() => Editor.IsLoaded, "Application theme startup");
        bool contrast = new AccessibilitySettings().HighContrast;
        var expected = (SolidColorBrush)LoadTheme(contrast ? "Palettes/HighContrast" : "Palettes/Nodify")["NodifyEditor.BackgroundBrush"];
        var applicationColor = Application.Current.Resources["NodifyEditor.BackgroundBrush"] as SolidColorBrush;
        Require(applicationColor?.Color == expected.Color,
            $"Application lookup expected {expected.Color}, got {applicationColor?.Color}.");
        var editorColor = (Editor.Background as SolidColorBrush)?.Color;
        Require(editorColor == expected.Color && Editor.Template is not null,
            $"Application editor style expected {expected.Color}, got {editorColor}.");

        var node = new Node { Header = "App brush" };
        Host.Children.Add(node);
        try
        {
            await WaitForAsync(() => node.IsLoaded, "Application styled node layout");
            var applicationHeader = (Application.Current.Resources["App.NodeHeaderBrush"] as SolidColorBrush)?.Color;
            var expectedHeader = contrast ? new UISettings().UIElementColor(UIElementType.Window) : Color.FromArgb(255, 38, 92, 130);
            var nodeHeader = (node.HeaderBrush as SolidColorBrush)?.Color;
            Require(applicationHeader == expectedHeader && nodeHeader == expectedHeader && node.Template is not null,
                $"Application node style expected {expectedHeader}, resource was {applicationHeader}, control was {nodeHeader}.");
        }
        finally
        {
            Host.Children.Remove(node);
        }
        Console.WriteLine("PASS application brush overrides with compatible implicit styles and default templates");
    }

    private static ResourceDictionary LoadTheme(string name) =>
        new() { Source = new Uri($"ms-appx:///Nodify.WinUI/Themes/{name}.xaml") };
}

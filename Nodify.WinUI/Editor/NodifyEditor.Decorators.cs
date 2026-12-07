using System;
using System.Collections;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Nodify.Interactivity;
using Windows.Foundation;

namespace Nodify;

public partial class NodifyEditor
{
    protected const string ElementDecoratorsHost = "PART_DecoratorsHost";

    public static readonly DependencyProperty DecoratorsProperty = DependencyProperty.Register(
        nameof(Decorators), typeof(IEnumerable), typeof(NodifyEditor), new PropertyMetadata(null));
    public static readonly DependencyProperty DecoratorTemplateProperty = DependencyProperty.Register(
        nameof(DecoratorTemplate), typeof(DataTemplate), typeof(NodifyEditor), new PropertyMetadata(null));
    public static readonly DependencyProperty DecoratorTemplateSelectorProperty = DependencyProperty.Register(
        nameof(DecoratorTemplateSelector), typeof(DataTemplateSelector), typeof(NodifyEditor), new PropertyMetadata(null));
    public static readonly DependencyProperty DecoratorContainerStyleProperty = DependencyProperty.Register(
        nameof(DecoratorContainerStyle), typeof(Style), typeof(NodifyEditor), new PropertyMetadata(null));
    public static readonly DependencyProperty DecoratorLocationMemberPathProperty = DependencyProperty.Register(
        nameof(DecoratorLocationMemberPath), typeof(string), typeof(NodifyEditor),
        new PropertyMetadata(null, static (editor, _) => ((NodifyEditor)editor).DecoratorsHost?.UpdateLocationBindings()));
    public static readonly DependencyProperty DecoratorsExtentProperty = DependencyProperty.Register(
        nameof(DecoratorsExtent), typeof(Rect), typeof(NodifyEditor), new PropertyMetadata(default(Rect)));

    private WeakReference<Control>? _focusBeforeDecorators;

    /// <summary>Enables the keyboard shortcuts that switch to and from the decorator layer.</summary>
    public static bool AutoRegisterDecoratorsLayer { get; set; }

    /// <summary>Focuses the first available decorator when the layer has no previous focus.</summary>
    public static bool AutoFocusFirstElement { get; set; } = true;

    public static bool AutoPanOnNodeFocus { get; set; } = true;
    public static double BringIntoViewEdgeOffset { get; set; } = 32d;

    internal ScaleTransform DecoratorInverseScale { get; } = new();

    public DecoratorsControl? DecoratorsHost { get; private set; }

    public IEnumerable? Decorators
    {
        get => (IEnumerable?)GetValue(DecoratorsProperty);
        set => SetValue(DecoratorsProperty, value);
    }

    public DataTemplate? DecoratorTemplate
    {
        get => (DataTemplate?)GetValue(DecoratorTemplateProperty);
        set => SetValue(DecoratorTemplateProperty, value);
    }

    public DataTemplateSelector? DecoratorTemplateSelector
    {
        get => (DataTemplateSelector?)GetValue(DecoratorTemplateSelectorProperty);
        set => SetValue(DecoratorTemplateSelectorProperty, value);
    }

    public Style? DecoratorContainerStyle
    {
        get => (Style?)GetValue(DecoratorContainerStyleProperty);
        set => SetValue(DecoratorContainerStyleProperty, value);
    }

    /// <summary>Gets or sets the model property bound two-way to each generated decorator's location.</summary>
    public string? DecoratorLocationMemberPath
    {
        get => (string?)GetValue(DecoratorLocationMemberPathProperty);
        set => SetValue(DecoratorLocationMemberPathProperty, value);
    }

    /// <summary>The combined bounds of decorators in graph coordinates.</summary>
    public Rect DecoratorsExtent
    {
        get => (Rect)GetValue(DecoratorsExtentProperty);
        set => SetValue(DecoratorsExtentProperty, value);
    }

    private void AttachDecoratorsHost()
    {
        var host = GetTemplateChild(ElementDecoratorsHost) as DecoratorsControl;
        if (ReferenceEquals(DecoratorsHost, host))
            return;
        DecoratorsHost?.SetEditor(null);
        DecoratorsExtent = default;
        DecoratorsHost = host;
        host?.SetEditor(this);
        RefreshNavigationHosts();
    }

    /// <summary>Switches keyboard focus to the decorator layer.</summary>
    public bool ActivateDecoratorsLayer()
    {
        if (DecoratorsHost is not { } host || XamlRoot is not { } root)
            return false;
        if (FocusManager.GetFocusedElement(root) is Control control && host.FindContainer(control) is null && OwnsFocus(control))
            _focusBeforeDecorators = new(control);
        if (!host.TryRestoreFocus() && (!AutoFocusFirstElement || !host.TryMoveFocus(FocusNavigationDirection.Next)))
            return false;
        RefreshNavigationHosts();
        if (ReferenceEquals(FindLayer(KeyboardNavigationLayerId.Decorators), host))
            ActivateLayer(host, moveFocus: false);
        return true;
    }

    /// <summary>Restores the editor focus that preceded activation of the decorator layer.</summary>
    public bool RestoreFocusFromDecoratorsLayer()
    {
        if (_focusBeforeDecorators?.TryGetTarget(out var control) == true && control.IsLoaded &&
            OwnsFocus(control) && control.Focus(FocusState.Keyboard))
        {
            SetLayerFromCurrentFocus();
            return true;
        }
        bool focused = Focus(FocusState.Programmatic);
        if (focused && ReferenceEquals(FindLayer(KeyboardNavigationLayerId.Nodes), this))
            ActivateLayer(this, moveFocus: false);
        return focused;
    }

    private bool OwnsFocus(DependencyObject control)
    {
        for (DependencyObject? parent = control; parent != null; parent = VisualTreeHelper.GetParent(parent))
            if (parent is NodifyEditor editor)
                return ReferenceEquals(this, editor);
        return false;
    }

}

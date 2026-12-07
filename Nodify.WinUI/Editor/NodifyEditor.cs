using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Nodify.Interactivity;

namespace Nodify;

/// <summary>Hosts graph items on a canvas and owns their selection and input mapping.</summary>
[TemplatePart(Name = ElementItemsHost, Type = typeof(ItemsPresenter))]
public partial class NodifyEditor : ItemsControl
{
    protected const string ElementItemsHost = "PART_ItemsHost";

    public static readonly DependencyProperty InputGesturesProperty = DependencyProperty.Register(
        nameof(InputGestures), typeof(EditorGestures), typeof(NodifyEditor), new PropertyMetadata(null));

    public NodifyEditor()
    {
        DefaultStyleKey = typeof(NodifyEditor);
        InitializeViewport();
        InitializeInput();
        InitializeSelection();
        InitializeConnections();
        InitializePendingConnections();
    }

    public EditorGestures? InputGestures
    {
        get => (EditorGestures?)GetValue(InputGesturesProperty);
        set => SetValue(InputGesturesProperty, value);
    }

    public EditorGestures ActualGestures => InputGestures ?? EditorGestures.Mappings;

    protected override bool IsItemItsOwnContainerOverride(object item) => item is ItemContainer or BaseConnection;

    protected override DependencyObject GetContainerForItemOverride() => new ItemContainer();
}

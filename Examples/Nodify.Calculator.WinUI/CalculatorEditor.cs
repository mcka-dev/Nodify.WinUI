using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;
using Nodify.Interactivity;

namespace Nodify.Calculator.WinUI;

public sealed partial class CalculatorEditor : NodifyEditor
{
    public CalculatorEditor()
    {
        GridCellSize = 15;
        var gestures = new EditorGestures();
        gestures.Apply(EditorGestures.Mappings);
        gestures.Editor.Cutting.Unbind();
        InputGestures = gestures;
    }

    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        if (element is ItemContainer container && item is OperationViewModel operation)
        {
            container.ContentTemplate = ItemTemplateSelector?.SelectTemplate(operation, container) ?? ItemTemplate;
            Bind(ItemContainer.LocationProperty, nameof(OperationViewModel.Location));
            Bind(ItemContainer.IsSelectedProperty, nameof(OperationViewModel.IsSelected));

            void Bind(DependencyProperty property, string path) =>
                container.SetBinding(property, new Binding
                {
                    Source = operation,
                    Path = new PropertyPath(path),
                    Mode = BindingMode.TwoWay
                });
        }
    }

    protected override void ClearContainerForItemOverride(DependencyObject element, object item)
    {
        if (element is ItemContainer container && item is OperationViewModel)
        {
            container.ClearValue(Microsoft.UI.Xaml.Controls.ContentControl.ContentTemplateProperty);
            container.ClearValue(ItemContainer.IsSelectedProperty);
            container.ClearValue(ItemContainer.LocationProperty);
        }
        base.ClearContainerForItemOverride(element, item);
    }
}

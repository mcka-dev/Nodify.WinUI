using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Nodify.Calculator.WinUI;

public sealed class OperationTemplateSelector : DataTemplateSelector
{
    public DataTemplate? Standard { get; set; }
    public DataTemplate? Expression { get; set; }
    public DataTemplate? Expando { get; set; }
    public DataTemplate? Group { get; set; }
    public DataTemplate? Graph { get; set; }
    public DataTemplate? Calculator { get; set; }
    public DataTemplate? Parameters { get; set; }

    protected override DataTemplate? SelectTemplateCore(object item) => item switch
    {
        OperationGraphViewModel => Graph,
        CalculatorOperationViewModel => Calculator,
        CalculatorInputOperationViewModel => Parameters,
        OperationGroupViewModel => Group,
        ExpressionOperationViewModel => Expression,
        ExpandoOperationViewModel => Expando,
        _ => Standard
    };

    protected override DataTemplate? SelectTemplateCore(object item, DependencyObject container) =>
        SelectTemplateCore(item);
}

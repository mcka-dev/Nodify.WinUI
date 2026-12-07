using Windows.Foundation;

namespace Nodify.Calculator.WinUI;

public static class CalculatorExample
{
    public static void Populate(CalculatorViewModel calculator)
    {
        var custom = calculator.OperationsMenu.AvailableOperations.Single(operation => operation.Type == OperationType.Expression);
        var add = calculator.OperationsMenu.AvailableOperations.Single(operation => operation.Title == nameof(OperationsContainer.Add));
        var left = (ExpressionOperationViewModel)OperationFactory.GetOperation(custom);
        left.Title = "Left value";
        left.Expression = "2";
        left.Location = new Point(32, 32);
        var right = (ExpressionOperationViewModel)OperationFactory.GetOperation(custom);
        right.Title = "Right value";
        right.Expression = "3";
        right.Location = new Point(32, 204);
        var sum = OperationFactory.GetOperation(add);
        sum.Location = new Point(328, 102);

        calculator.Operations.AddRange(new[] { left, right, sum });
        calculator.Connect(left.Output!, sum.Input[0]);
        calculator.Connect(right.Output!, sum.Input[1]);
        calculator.History.Clear();
    }
}

using StringMath;
using System.Collections.Generic;
using System.Linq;

namespace Nodify.Calculator;

public class ExpressionOperationViewModel : OperationViewModel
{
    private MathExpr? _expr;
    private string? _expression;
    public string? Expression
    {
        get => _expression;
        set => SetProperty(ref _expression, value)
            .Then(GenerateInput);
    }

    private void GenerateInput()
    {
        try
        {
            _expr = Expression!.ToMathExpr();
            ConnectorViewModel[] toRemove = Input.Where(i => !_expr.LocalVariables.Contains(i.Title)).ToArray();
            toRemove.ForEach(i => Input.Remove(i));
            HashSet<string> existingVars = Input.Select(s => s.Title).OfType<string>().ToHashSet();

            foreach (string variable in _expr.LocalVariables.Except(existingVars))
            {
                Input.Add(new ConnectorViewModel
                {
                    Title = variable
                });
            }

            OnInputValueChanged();
        }
        catch
        {
            // Keep the existing ports while the edited expression is invalid.
        }
    }

    protected override void OnInputValueChanged()
    {
        if (Output != null && _expr != null)
        {
            try
            {
                Input.ForEach(i => _expr.Substitute(i.Title!, i.Value));
                Output.Value = _expr.Result;
            }
            catch
            {
                // Preserve the last result while an operation or expression is incomplete.
            }
        }
    }
}

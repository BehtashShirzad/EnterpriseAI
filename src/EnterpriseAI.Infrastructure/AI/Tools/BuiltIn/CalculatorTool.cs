namespace EnterpriseAI.Infrastructure.AI.Tools.BuiltIn;

public sealed class CalculatorTool
{
    public decimal Calculate(
        decimal left,
        decimal right,
        CalculationOperation operation)
    {
        return operation switch
        {
            CalculationOperation.Add =>
                left + right,

            CalculationOperation.Subtract =>
                left - right,

            CalculationOperation.Multiply =>
                left * right,

            CalculationOperation.Divide when right != 0 =>
                left / right,

            CalculationOperation.Divide =>
                throw new DivideByZeroException(),

            _ => throw new ArgumentOutOfRangeException(
                nameof(operation))
        };
    }
}
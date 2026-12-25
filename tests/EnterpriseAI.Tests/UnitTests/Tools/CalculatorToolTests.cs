using EnterpriseAI.Infrastructure.AI.Tools.BuiltIn;
using Microsoft.Extensions.AI;
using System.Text.Json;

namespace EnterpriseAI.Tests.UnitTests.Tools;

public sealed class CalculatorToolTests
{
    [Theory]
    [InlineData(CalculationOperation.Add, 15)]
    [InlineData(CalculationOperation.Subtract, 5)]
    [InlineData(CalculationOperation.Multiply, 50)]
    [InlineData(CalculationOperation.Divide, 2)]
    public void Calculate_ShouldReturnExpectedResult(
        CalculationOperation operation,
        int expected)
    {
        var tool = new CalculatorTool();

        var result = tool.Calculate(
            10m,
            5m,
            operation);

        Assert.Equal((decimal)expected, result);
    }

    [Fact]
    public void Calculate_WhenDividingByZero_ShouldThrow()
    {
        var tool = new CalculatorTool();

        Assert.Throws<DivideByZeroException>(() =>
            tool.Calculate(
                10m,
                0m,
                CalculationOperation.Divide));
    }

    [Fact]
    public void Calculate_WhenOperationIsInvalid_ShouldThrow()
    {
        var tool = new CalculatorTool();

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            tool.Calculate(
                10m,
                5m,
                (CalculationOperation)999));
    }

    [Fact]
    public async Task InvokeAsync_ShouldBindArgumentsAndCalculate()
    {
        var tool = new CalculatorTool();

        var function =
            CalculatorToolDefinition.Create(tool);

        var arguments = new AIFunctionArguments
        {
            ["left"] = 20m,
            ["right"] = 5m,
            ["operation"] = "Multiply"
        };

        var result = await function.InvokeAsync(arguments);

        Assert.NotNull(result);

        var json = JsonSerializer.SerializeToElement(result);

        Assert.Equal(100m, json.GetDecimal());
    }
}
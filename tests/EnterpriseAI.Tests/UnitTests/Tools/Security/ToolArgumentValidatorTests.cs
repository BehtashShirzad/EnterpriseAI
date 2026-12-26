using EnterpriseAI.Infrastructure.AI.Tools.BuiltIn;
using EnterpriseAI.Infrastructure.AI.Tools.Security;
using Microsoft.Extensions.AI;
using System.Text.Json;

namespace EnterpriseAI.Tests.UnitTests.Tools.Security;

public sealed class ToolArgumentValidatorTests
{
    [Fact]
    public void Validate_WhenSystemTimeHasNoArguments_ShouldSucceed()
    {
        ToolArgumentValidator.Validate(
            SystemTimeToolDefinition.Name,
            new AIFunctionArguments());
    }

    [Fact]
    public void Validate_WhenSystemTimeHasArguments_ShouldThrow()
    {
        var arguments = new AIFunctionArguments
        {
            ["unexpected"] = "value"
        };

        Assert.Throws<ArgumentException>(() =>
            ToolArgumentValidator.Validate(
                SystemTimeToolDefinition.Name,
                arguments));
    }

    [Theory]
    [InlineData("Add")]
    [InlineData("Subtract")]
    [InlineData("Multiply")]
    [InlineData("Divide")]
    public void Validate_WhenCalculatorArgumentsAreValid_ShouldSucceed(
        string operation)
    {
        var arguments = new AIFunctionArguments
        {
            ["left"] = 120m,
            ["right"] = 30m,
            ["operation"] = operation
        };

        ToolArgumentValidator.Validate(
            CalculatorToolDefinition.Name,
            arguments);
    }

    [Theory]
    [InlineData("Delete")]
    [InlineData("Unknown")]
    [InlineData("1")]
    [InlineData("")]
    [InlineData(null)]
    public void Validate_WhenOperationIsInvalid_ShouldThrow(
        string? operation)
    {
        var arguments = new AIFunctionArguments
        {
            ["left"] = 120m,
            ["right"] = 30m,
            ["operation"] = operation
        };

        Assert.Throws<ArgumentException>(() =>
            ToolArgumentValidator.Validate(
                CalculatorToolDefinition.Name,
                arguments));
    }

    [Fact]
    public void Validate_WhenArgumentIsMissing_ShouldThrow()
    {
        var arguments = new AIFunctionArguments
        {
            ["left"] = 120m,
            ["operation"] = "Add"
        };

        Assert.Throws<ArgumentException>(() =>
            ToolArgumentValidator.Validate(
                CalculatorToolDefinition.Name,
                arguments));
    }

    [Fact]
    public void Validate_WhenExtraArgumentExists_ShouldThrow()
    {
        var arguments = new AIFunctionArguments
        {
            ["left"] = 120m,
            ["right"] = 30m,
            ["operation"] = "Add",
            ["unexpected"] = true
        };

        Assert.Throws<ArgumentException>(() =>
            ToolArgumentValidator.Validate(
                CalculatorToolDefinition.Name,
                arguments));
    }

    [Theory]
    [InlineData("120")]
    [InlineData(true)]
    [InlineData(null)]
    public void Validate_WhenOperandTypeIsInvalid_ShouldThrow(
        object? value)
    {
        var arguments = new AIFunctionArguments
        {
            ["left"] = value,
            ["right"] = 30m,
            ["operation"] = "Add"
        };

        Assert.Throws<ArgumentException>(() =>
            ToolArgumentValidator.Validate(
                CalculatorToolDefinition.Name,
                arguments));
    }

    [Fact]
    public void Validate_WhenArgumentsAreJsonElements_ShouldSucceed()
    {
        var arguments = new AIFunctionArguments
        {
            ["left"] = JsonSerializer.SerializeToElement(120),
            ["right"] = JsonSerializer.SerializeToElement(30),
            ["operation"] =
                JsonSerializer.SerializeToElement("Multiply")
        };

        ToolArgumentValidator.Validate(
            CalculatorToolDefinition.Name,
            arguments);
    }

    [Fact]
    public void Validate_WhenOperationIsNumeric_ShouldThrow()
    {
        var arguments = new AIFunctionArguments
        {
            ["left"] = 120m,
            ["right"] = 30m,
            ["operation"] = 1
        };

        Assert.Throws<ArgumentException>(() =>
            ToolArgumentValidator.Validate(
                CalculatorToolDefinition.Name,
                arguments));
    }

    [Fact]
    public void Validate_WhenToolIsUnknown_ShouldThrow()
    {
        Assert.Throws<UnauthorizedAccessException>(() =>
            ToolArgumentValidator.Validate(
                "unknown_tool",
                new AIFunctionArguments()));
    }
}
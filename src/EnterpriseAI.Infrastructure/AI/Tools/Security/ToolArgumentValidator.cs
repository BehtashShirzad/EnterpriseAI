using EnterpriseAI.Infrastructure.AI.Tools.BuiltIn;
using Microsoft.Extensions.AI;
using System.Text.Json;

namespace EnterpriseAI.Infrastructure.AI.Tools.Security;

public static class ToolArgumentValidator
{
    public static void Validate(
        string toolName,
        AIFunctionArguments arguments)
    {
        switch (toolName)
        {
            case SystemTimeToolDefinition.Name:
                ValidateSystemTime(arguments);
                break;

            case CalculatorToolDefinition.Name:
                ValidateCalculator(arguments);
                break;

            default:
                throw new UnauthorizedAccessException(
                    "Tool execution is not permitted.");
        }
    }

    private static void ValidateSystemTime(
        AIFunctionArguments arguments)
    {
        if (arguments.Count != 0)
        {
            throw new ArgumentException(
                "System time tool does not accept arguments.");
        }
    }

    private static void ValidateCalculator(
        AIFunctionArguments arguments)
    {
        if (arguments.Count != 3 ||
            arguments.Keys.Any(key =>
                key is not ("left" or "right" or "operation")))
        {
            throw new ArgumentException(
                "Invalid calculator arguments.");
        }

        if (!arguments.TryGetValue("left", out var left)
            || !IsDecimal(left))
        {
            throw new ArgumentException(
                "Invalid left operand.");
        }

        if (!arguments.TryGetValue("right", out var right)
            || !IsDecimal(right))
        {
            throw new ArgumentException(
                "Invalid right operand.");
        }

        if (!arguments.TryGetValue("operation", out var operation)
            || !IsValidOperation(operation))
        {
            throw new ArgumentException(
                "Invalid calculation operation.");
        }
    }

    private static bool IsDecimal(object? value)
    {
        return value switch
        {
            JsonElement
            {
                ValueKind: JsonValueKind.Number
            } json => json.TryGetDecimal(out _),

            decimal or byte or sbyte or short or ushort
                or int or uint or long or ulong => true,

            double number when double.IsFinite(number) =>
                JsonSerializer.SerializeToElement(number)
                    .TryGetDecimal(out _),

            float number when float.IsFinite(number) =>
                JsonSerializer.SerializeToElement(number)
                    .TryGetDecimal(out _),

            _ => false
        };
    }

    private static bool IsValidOperation(object? value)
    {
        var operation = value switch
        {
            string text => text,

            JsonElement
            {
                ValueKind: JsonValueKind.String
            } json => json.GetString(),

            _ => null
        };

        return operation is
            "Add" or
            "Subtract" or
            "Multiply" or
            "Divide";
    }
}
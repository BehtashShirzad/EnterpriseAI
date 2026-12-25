using Microsoft.Extensions.AI;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EnterpriseAI.Infrastructure.AI.Tools.BuiltIn;

public static class CalculatorToolDefinition
{
    public const string Name = "calculate";

    public const string Description = """
        Performs arithmetic calculations using two numbers.
        Supported operations are Add, Subtract,
        Multiply and Divide.
        """;

    public static AIFunction Create(CalculatorTool tool)
    {
        ArgumentNullException.ThrowIfNull(tool);

        var options = new JsonSerializerOptions(
            JsonSerializerOptions.Default);

        options.Converters.Add(
            new JsonStringEnumConverter<CalculationOperation>(
                namingPolicy: null,
                allowIntegerValues: false));

        return AIFunctionFactory.Create(
            method: tool.Calculate,
            name: Name,
            description: Description,
            serializerOptions: options);
    }
}
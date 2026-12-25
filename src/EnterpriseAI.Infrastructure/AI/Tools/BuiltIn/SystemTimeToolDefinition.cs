using Microsoft.Extensions.AI;

namespace EnterpriseAI.Infrastructure.AI.Tools.BuiltIn;

public static class SystemTimeToolDefinition
{
    public const string Name = "get_current_utc_time";

    public const string Description =
        "Returns the current UTC date and time.";

    public static AIFunction Create(SystemTimeTool tool)
    {
        ArgumentNullException.ThrowIfNull(tool);

        return AIFunctionFactory.Create(
            method: tool.GetCurrentUtcTime,
            name: Name,
            description: Description);
    }
}
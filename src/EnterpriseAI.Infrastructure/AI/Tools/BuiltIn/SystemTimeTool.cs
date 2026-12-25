namespace EnterpriseAI.Infrastructure.AI.Tools.BuiltIn;

public sealed class SystemTimeTool(TimeProvider timeProvider)
{
    public DateTimeOffset GetCurrentUtcTime()
    {
        return timeProvider.GetUtcNow();
    }
}
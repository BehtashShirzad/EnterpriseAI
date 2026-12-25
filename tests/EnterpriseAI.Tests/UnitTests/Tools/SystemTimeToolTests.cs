using EnterpriseAI.Infrastructure.AI.Tools.BuiltIn;
using Microsoft.Extensions.AI;
using System.Text.Json;

namespace EnterpriseAI.Tests.UnitTests.Tools;

public sealed class SystemTimeToolTests
{
    [Fact]
    public void GetCurrentUtcTime_ShouldReturnProviderTime()
    {
        // Arrange

        var expected = new DateTimeOffset(
            2026, 12, 26, 10, 30, 0,
            TimeSpan.Zero);

        var timeProvider = new FixedTimeProvider(expected);

        var tool = new SystemTimeTool(timeProvider);

        // Act

        var result = tool.GetCurrentUtcTime();

        // Assert

        Assert.Equal(expected, result);
        Assert.Equal(TimeSpan.Zero, result.Offset);
    }

    [Fact]
    public void Create_ShouldReturnFunctionWithCorrectMetadata()
    {
        // Arrange

        var tool = new SystemTimeTool(TimeProvider.System);

        // Act

        var function = SystemTimeToolDefinition.Create(tool);

        // Assert

        Assert.Equal(
            "get_current_utc_time",
            function.Name);

        Assert.Equal(
            "Returns the current UTC date and time.",
            function.Description);

        Assert.Equal(
            "object",
            function.JsonSchema
                .GetProperty("type")
                .GetString());
    }

    [Fact]
    public async Task InvokeAsync_ShouldReturnCurrentUtcTime()
    {
        // Arrange

        var expected = new DateTimeOffset(
            2026, 12, 26, 10, 30, 0,
            TimeSpan.Zero);

        var timeProvider = new FixedTimeProvider(expected);

        var tool = new SystemTimeTool(timeProvider);

        var function = SystemTimeToolDefinition.Create(tool);

        // Act

        var result = await function.InvokeAsync(
            new AIFunctionArguments());

        // Assert

        Assert.NotNull(result);

        var json = JsonSerializer.SerializeToElement(result);

        Assert.Equal(
            expected,
            json.GetDateTimeOffset());
    }

    private sealed class FixedTimeProvider(
        DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow()
        {
            return utcNow;
        }
    }
}
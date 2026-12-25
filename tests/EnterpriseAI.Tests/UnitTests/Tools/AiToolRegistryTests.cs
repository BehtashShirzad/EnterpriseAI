using EnterpriseAI.Infrastructure.AI.Tools.BuiltIn;
using EnterpriseAI.Infrastructure.AI.Tools.Registry;

namespace EnterpriseAI.Tests.UnitTests.Tools;

public sealed class AiToolRegistryTests
{
    [Fact]
    public void GetAll_ShouldReturnRegisteredFunctions()
    {
        // Arrange

        var tool = new SystemTimeTool(TimeProvider.System);

        var function = SystemTimeToolDefinition.Create(tool);

        var registry = new AiToolRegistry([function]);

        // Act

        var functions = registry.GetAll();

        // Assert

        var registered = Assert.Single(functions);

        Assert.Same(function, registered);

        Assert.Equal(
            "get_current_utc_time",
            registered.Name);
    }


    [Fact]
    public void TryGet_WhenToolExists_ShouldReturnFunction()
    {
        // Arrange

        var tool = new SystemTimeTool(TimeProvider.System);

        var function = SystemTimeToolDefinition.Create(tool);

        var registry = new AiToolRegistry([function]);

        // Act

        var found = registry.TryGet(
            "get_current_utc_time",
            out var result);

        // Assert

        Assert.True(found);
        Assert.Same(function, result);
    }
}
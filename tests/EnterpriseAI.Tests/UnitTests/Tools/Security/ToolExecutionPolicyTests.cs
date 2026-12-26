using EnterpriseAI.Infrastructure.AI.Tools.BuiltIn;
using EnterpriseAI.Infrastructure.AI.Tools.Security;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging.Abstractions;

namespace EnterpriseAI.Tests.UnitTests.Tools.Security;

public sealed class ToolExecutionPolicyTests
{
    private readonly ToolExecutionPolicy _policy =
        new(NullLogger<ToolExecutionPolicy>.Instance);

    [Theory]
    [InlineData(SystemTimeToolDefinition.Name, true)]
    [InlineData(CalculatorToolDefinition.Name, true)]
    [InlineData("unknown_tool", false)]
    [InlineData("delete_system", false)]
    [InlineData("CALCULATE", false)]
    public void IsAllowed_ShouldReturnExpectedResult(
        string toolName,
        bool expected)
    {
        Assert.Equal(
            expected,
            ToolExecutionPolicy.IsAllowed(toolName));
    }

    [Fact]
    public async Task Invoke_WhenToolIsAllowed_ShouldExecute()
    {
        var executionCount = 0;

        var function = AIFunctionFactory.Create(
            method: () =>
            {
                executionCount++;
                return 42;
            },
            name: SystemTimeToolDefinition.Name);

        var context = CreateContext(function);

        var result = await _policy.InvokeAsync(
            context,
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(1, executionCount);
    }

    [Fact]
    public async Task Invoke_WhenToolIsUnauthorized_ShouldNotExecute()
    {
        var executionCount = 0;

        var function = AIFunctionFactory.Create(
            method: () =>
            {
                executionCount++;
                return 42;
            },
            name: "unauthorized_tool");

        var context = CreateContext(function);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _policy.InvokeAsync(
                context,
                CancellationToken.None).AsTask());

        Assert.Equal(0, executionCount);
    }

    [Fact]
    public async Task Invoke_WhenArgumentsAreInvalid_ShouldNotExecute()
    {
        var executionCount = 0;

        var function = AIFunctionFactory.Create(
            method: () =>
            {
                executionCount++;
                return 42;
            },
            name: SystemTimeToolDefinition.Name);

        var arguments = new AIFunctionArguments
        {
            ["unexpected"] = "value"
        };

        var context = CreateContext(
            function,
            arguments);

        await Assert.ThrowsAsync<ArgumentException>(
            () => _policy.InvokeAsync(
                context,
                CancellationToken.None).AsTask());

        Assert.Equal(0, executionCount);
    }

    [Fact]
    public async Task Invoke_WhenFunctionLimitExceeded_ShouldNotExecute()
    {
        var executionCount = 0;

        var function = AIFunctionFactory.Create(
            method: () =>
            {
                executionCount++;
                return 42;
            },
            name: SystemTimeToolDefinition.Name);

        var context = CreateContext(
            function,
            functionCount: 3);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _policy.InvokeAsync(
                context,
                CancellationToken.None).AsTask());

        Assert.Equal(0, executionCount);
    }

    [Fact]
    public async Task Invoke_WhenCancelled_ShouldNotExecute()
    {
        var executionCount = 0;

        var function = AIFunctionFactory.Create(
            method: () =>
            {
                executionCount++;
                return 42;
            },
            name: SystemTimeToolDefinition.Name);

        var context = CreateContext(function);

        using var cts = new CancellationTokenSource();

        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => _policy.InvokeAsync(
                context,
                cts.Token).AsTask());

        Assert.Equal(0, executionCount);
    }

    [Fact]
    public async Task Invoke_WhenToolTimeoutExceeded_ShouldThrow()
    {
        var cancellationObserved = false;

        Func<CancellationToken, Task<int>> slowTool =
            async cancellationToken =>
            {
                try
                {
                    await Task.Delay(
                        TimeSpan.FromSeconds(10),
                        cancellationToken);

                    return 42;
                }
                catch (OperationCanceledException)
                {
                    cancellationObserved = true;
                    throw;
                }
            };

        var function = AIFunctionFactory.Create(
            method: slowTool,
            name: SystemTimeToolDefinition.Name);

        var context = CreateContext(function);

        await Assert.ThrowsAsync<TimeoutException>(
            () => _policy.InvokeAsync(
                context,
                CancellationToken.None).AsTask());

        Assert.True(cancellationObserved);
    }

    private static FunctionInvocationContext CreateContext(
        AIFunction function,
        AIFunctionArguments? arguments = null,
        int functionCount = 1)
    {
        arguments ??= new AIFunctionArguments();

        return new FunctionInvocationContext
        {
            Function = function,
            Arguments = arguments,

            CallContent = new FunctionCallContent(
                "call-1",
                function.Name,
                arguments),

            Messages = new List<ChatMessage>(),

            Options = new ChatOptions(),

            Iteration = 1,
            FunctionCallIndex = 0,
            FunctionCount = functionCount,
            IsStreaming = false
        };
    }
}
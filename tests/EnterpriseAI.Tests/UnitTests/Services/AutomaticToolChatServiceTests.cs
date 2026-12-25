using EnterpriseAI.Infrastructure.AI;
using EnterpriseAI.Infrastructure.AI.Services;
using EnterpriseAI.Infrastructure.AI.Tools.BuiltIn;
using EnterpriseAI.Infrastructure.AI.Tools.Registry;
using EnterpriseAI.Tests.Fakes;
using Microsoft.Extensions.AI;
using System.Text.Json;

namespace EnterpriseAI.Tests.UnitTests.Services;

public sealed class AutomaticToolChatServiceTests
{
    [Fact]
    public async Task GetResponse_ShouldAutomaticallyInvokeTool()
    {
        // Arrange

        var tool = new SystemTimeTool(TimeProvider.System);

        var function =
            SystemTimeToolDefinition.Create(tool);

        var registry = new AiToolRegistry([function]);

        var firstResponse = new ChatResponse(
            new ChatMessage(
                ChatRole.Assistant,
                [
                    new FunctionCallContent(
                        "call_001",
                        SystemTimeToolDefinition.Name)
                ]));

        var secondResponse = new ChatResponse(
            new ChatMessage(
                ChatRole.Assistant,
                "Current UTC time received."));

        var fakeClient = new FakeChatClient(
            updates: [],
            responses:
            [
                firstResponse,
                secondResponse
            ]);

        using var pipeline = new ChatClientBuilder(fakeClient)
            .UseFunctionInvocation(configure: client =>
            {
                client.MaximumIterationsPerRequest = 3;
                client.AllowConcurrentInvocation = false;
                client.IncludeDetailedErrors = false;
                client.MaximumConsecutiveErrorsPerRequest = 0;
                client.TerminateOnUnknownCalls = true;
            })
            .Build();

        var service = new AutomaticToolChatService(
            pipeline,
            registry,
            new AiSettings());

        // Act

        var result = await service.GetResponseAsync(
            "What is the current UTC time?");

        // Assert

        Assert.Equal(
            "Current UTC time received.",
            result);

        Assert.Equal(2, fakeClient.ResponseCallCount);

        var secondRequest =
            fakeClient.ReceivedMessageHistory[1];

        var toolResult = Assert.Single(
            secondRequest
                .SelectMany(x => x.Contents)
                .OfType<FunctionResultContent>());

        Assert.Equal(
            "call_001",
            toolResult.CallId);

        Assert.NotNull(toolResult.Result);
    }

    private static IChatClient CreatePipeline(
    FakeChatClient fakeClient)
    {
        return new ChatClientBuilder(fakeClient)
            .UseFunctionInvocation(configure: client =>
            {
                client.MaximumIterationsPerRequest = 3;
                client.AllowConcurrentInvocation = false;
                client.IncludeDetailedErrors = false;
                client.MaximumConsecutiveErrorsPerRequest = 0;
                client.TerminateOnUnknownCalls = true;
            })
            .Build();
    }

    [Fact]
    public async Task GetResponse_WhenCalculatorRequested_ShouldExecuteCalculator()
    {
        // Arrange

        var firstResponse = CreateCalculatorCall();

        var secondResponse = new ChatResponse(
            new ChatMessage(
                ChatRole.Assistant,
                "The result is 100."));

        using var pipeline = CreatePipeline(
            new FakeChatClient(
                updates: [],
                responses:
                [
                    firstResponse,
                secondResponse
                ]));

        var fakeClient =
            pipeline.GetService<FakeChatClient>()
            ?? throw new InvalidOperationException(
                "FakeChatClient is missing.");

        var service = new AutomaticToolChatService(
            pipeline,
            CreateRegistry(),
            new AiSettings());

        // Act

        var result = await service.GetResponseAsync(
            "Calculate 20 multiplied by 5.");

        // Assert

        Assert.Equal("The result is 100.", result);

        Assert.Equal(2, fakeClient.ResponseCallCount);

        var secondRequest =
            fakeClient.ReceivedMessageHistory[1];

        var toolResult = Assert.Single(
            secondRequest
                .SelectMany(x => x.Contents)
                .OfType<FunctionResultContent>());

        Assert.Equal("calc_001", toolResult.CallId);

        var json =
            JsonSerializer.SerializeToElement(
                toolResult.Result);

        Assert.Equal(100m, json.GetDecimal());
    }

    [Fact]
    public async Task GetResponse_WhenMultipleToolsRequested_ShouldExecuteBoth()
    {
        // Arrange

        var firstResponse = new ChatResponse(
            new ChatMessage(
                ChatRole.Assistant,
                [
                    new FunctionCallContent(
                    "time_001",
                    SystemTimeToolDefinition.Name),

                new FunctionCallContent(
                    "calc_001",
                    CalculatorToolDefinition.Name,
                    new Dictionary<string, object?>
                    {
                        ["left"] = 20m,
                        ["right"] = 5m,
                        ["operation"] = "Multiply"
                    })
                ]));

        var secondResponse = new ChatResponse(
            new ChatMessage(
                ChatRole.Assistant,
                "The time was retrieved and the result is 100."));

        var fakeClient = new FakeChatClient(
            updates: [],
            responses:
            [
                firstResponse,
            secondResponse
            ]);

        using var pipeline = CreatePipeline(fakeClient);

        var service = new AutomaticToolChatService(
            pipeline,
            CreateRegistry(),
            new AiSettings());

        // Act

        var result = await service.GetResponseAsync(
            "Get the UTC time and multiply 20 by 5.");

        // Assert

        Assert.Equal(
            "The time was retrieved and the result is 100.",
            result);

        Assert.Equal(2, fakeClient.ResponseCallCount);

        var secondRequest =
            fakeClient.ReceivedMessageHistory[1];

        var toolResults = secondRequest
            .SelectMany(x => x.Contents)
            .OfType<FunctionResultContent>()
            .ToArray();

        Assert.Equal(2, toolResults.Length);

        var timeResult = Assert.Single(
            toolResults,
            x => x.CallId == "time_001");

        var calculatorResult = Assert.Single(
            toolResults,
            x => x.CallId == "calc_001");

        var timeJson = JsonSerializer.SerializeToElement(
            timeResult.Result);

        Assert.Equal(
            TimeSpan.Zero,
            timeJson.GetDateTimeOffset().Offset);

        var calculatorJson =
            JsonSerializer.SerializeToElement(
                calculatorResult.Result);

        Assert.Equal(
            100m,
            calculatorJson.GetDecimal());
    }

    [Fact]
    public async Task GetResponse_WhenNoToolNeeded_ShouldReturnDirectAnswer()
    {
        var fakeClient = new FakeChatClient(
            updates: [],
            response: new ChatResponse(
                new ChatMessage(
                    ChatRole.Assistant,
                    "Hello!")));

        using var pipeline = CreatePipeline(fakeClient);

        var service = new AutomaticToolChatService(
            pipeline,
            CreateRegistry(),
            new AiSettings());

        var result = await service.GetResponseAsync("Hello");

        Assert.Equal("Hello!", result);

        Assert.Equal(1, fakeClient.ResponseCallCount);
    }

    private static AiToolRegistry CreateRegistry()
    {
        var timeTool = SystemTimeToolDefinition.Create(
            new SystemTimeTool(TimeProvider.System));

        var calculatorTool = CalculatorToolDefinition.Create(
            new CalculatorTool());

        return new AiToolRegistry(
            [timeTool, calculatorTool]);
    }

    private static ChatResponse CreateCalculatorCall()
    {
        return new ChatResponse(
            new ChatMessage(
                ChatRole.Assistant,
                [
                    new FunctionCallContent(
                    "calc_001",
                    CalculatorToolDefinition.Name,
                    new Dictionary<string, object?>
                    {
                        ["left"] = 20m,
                        ["right"] = 5m,
                        ["operation"] = "Multiply"
                    })
                ]));
    }
}
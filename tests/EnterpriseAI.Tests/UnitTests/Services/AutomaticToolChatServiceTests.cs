using EnterpriseAI.Infrastructure.AI;
using EnterpriseAI.Infrastructure.AI.Services;
using EnterpriseAI.Infrastructure.AI.Tools.BuiltIn;
using EnterpriseAI.Infrastructure.AI.Tools.Registry;
using EnterpriseAI.Tests.Fakes;
using Microsoft.Extensions.AI;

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
}
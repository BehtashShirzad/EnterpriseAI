using EnterpriseAI.Infrastructure.AI;
using EnterpriseAI.Infrastructure.AI.Services;
using EnterpriseAI.Infrastructure.AI.Tools.BuiltIn;
using EnterpriseAI.Infrastructure.AI.Tools.Registry;
using EnterpriseAI.Tests.Fakes;
using Microsoft.Extensions.AI;
using System.Text.Json;

namespace EnterpriseAI.Tests.UnitTests.Services;

public sealed class ManualToolChatServiceTests
{
    [Fact]
    public async Task GetResponse_WhenToolRequested_ShouldExecuteToolAndReturnFinalAnswer()
    {
        // Arrange

        var expectedTime = new DateTimeOffset(
            2026, 12, 26, 10, 30, 0,
            TimeSpan.Zero);

        var tool = new SystemTimeTool(
            new FixedTimeProvider(expectedTime));

        var function =
            SystemTimeToolDefinition.Create(tool);

        var registry = new AiToolRegistry([function]);

        var functionCall = new FunctionCallContent(
            callId: "call_001",
            name: "get_current_utc_time");

        var firstResponse = new ChatResponse(
            new ChatMessage(
                ChatRole.Assistant,
                [functionCall]));

        var secondResponse = new ChatResponse(
            new ChatMessage(
                ChatRole.Assistant,
                "The current UTC time is 10:30 AM."));

        using var fakeClient = new FakeChatClient(
            updates: [],
            responses:
            [
                firstResponse,
                secondResponse
            ]);

        var service = new ManualToolChatService(
            fakeClient,
            registry,
            new AiSettings());

        // Act

        var result = await service.GetResponseAsync(
            "What is the current UTC time?");

        // Assert

        Assert.Equal(
            "The current UTC time is 10:30 AM.",
            result);

        Assert.Equal(2, fakeClient.ResponseCallCount);

        Assert.Equal(0, fakeClient.StreamingCallCount);

        Assert.Equal(
            2,
            fakeClient.ReceivedMessageHistory.Count);

        var secondRequest =
            fakeClient.ReceivedMessageHistory[1];

        var toolMessage = Assert.Single(
            secondRequest,
            x => x.Role == ChatRole.Tool);

        var toolResult = Assert.Single(
            toolMessage.Contents
                .OfType<FunctionResultContent>());

        Assert.Equal(
            "call_001",
            toolResult.CallId);

        var json =
            JsonSerializer.SerializeToElement(
                toolResult.Result);

        Assert.Equal(
            expectedTime,
            json.GetDateTimeOffset());
    }

    [Fact]
    public async Task GetResponse_WhenNoToolRequested_ShouldReturnDirectAnswer()
    {
        using var fakeClient = new FakeChatClient(
            updates: [],
            response: CreateTextResponse("Hello!"));

        var service = CreateService(fakeClient);

        var result = await service.GetResponseAsync("Hello");

        Assert.Equal("Hello!", result);
        Assert.Equal(1, fakeClient.ResponseCallCount);
    }


    [Fact]
    public async Task GetResponse_WhenToolIsNotAllowed_ShouldThrow()
    {
        using var fakeClient = new FakeChatClient(
            updates: [],
            response: CreateToolResponse(
                new FunctionCallContent(
                    "call_001",
                    "unknown_tool")));

        var service = CreateService(fakeClient);

        var exception =
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.GetResponseAsync("Hello"));

        Assert.Equal(
            "The requested tool is not allowed.",
            exception.Message);

        Assert.Equal(1, fakeClient.ResponseCallCount);
    }


    [Fact]
    public async Task GetResponse_WhenUnexpectedArgumentsExist_ShouldThrow()
    {
        var arguments = new Dictionary<string, object?>
        {
            ["unexpected"] = "value"
        };

        using var fakeClient = new FakeChatClient(
            updates: [],
            response: CreateToolResponse(
                new FunctionCallContent(
                    "call_001",
                    SystemTimeToolDefinition.Name,
                    arguments)));

        var service = CreateService(fakeClient);

        var exception =
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.GetResponseAsync(
                    "What is the current time?"));

        Assert.Equal(
            "The requested tool does not accept arguments.",
            exception.Message);

        Assert.Equal(1, fakeClient.ResponseCallCount);
    }

    [Fact]
    public async Task GetResponse_WhenMultipleToolsRequested_ShouldThrow()
    {
        using var fakeClient = new FakeChatClient(
            updates: [],
            response: CreateToolResponse(
                new FunctionCallContent(
                    "call_001",
                    SystemTimeToolDefinition.Name),

                new FunctionCallContent(
                    "call_002",
                    SystemTimeToolDefinition.Name)));

        var service = CreateService(fakeClient);

        var exception =
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.GetResponseAsync(
                    "What is the current time?"));

        Assert.Equal(
            "Multiple tool calls are not supported yet.",
            exception.Message);

        Assert.Equal(1, fakeClient.ResponseCallCount);
    }

    [Fact]
    public async Task GetResponse_WhenMaximumToolRoundsExceeded_ShouldThrow()
    {
        using var fakeClient = new FakeChatClient(
            updates: [],
            responses:
            [
                CreateToolResponse(
                new FunctionCallContent(
                    "call_001",
                    SystemTimeToolDefinition.Name)),

            CreateToolResponse(
                new FunctionCallContent(
                    "call_002",
                    SystemTimeToolDefinition.Name)),

            CreateToolResponse(
                new FunctionCallContent(
                    "call_003",
                    SystemTimeToolDefinition.Name))
            ]);

        var service = CreateService(fakeClient);

        var exception =
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.GetResponseAsync(
                    "What is the current time?"));

        Assert.Equal(
            "The maximum number of tool rounds was exceeded.",
            exception.Message);

        Assert.Equal(3, fakeClient.ResponseCallCount);

        var lastRequest =
            fakeClient.ReceivedMessageHistory[^1];

        Assert.Equal(
            2,
            lastRequest.Count(x => x.Role == ChatRole.Tool));
    }

    [Fact]
    public async Task GetResponse_WhenCancelled_ShouldNotCallProvider()
    {
        using var fakeClient = new FakeChatClient(
            updates: []);

        var service = CreateService(fakeClient);

        using var cts = new CancellationTokenSource();

        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => service.GetResponseAsync(
                "What is the current time?",
                cts.Token));

        Assert.Equal(0, fakeClient.ResponseCallCount);
    }

    [Fact]
    public async Task GetResponse_WhenResponseIsEmpty_ShouldThrow()
    {
        using var fakeClient = new FakeChatClient(
            updates: [],
            response: CreateTextResponse(""));

        var service = CreateService(fakeClient);

        var exception =
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.GetResponseAsync("Hello"));

        Assert.Equal(
            "The AI provider returned an empty response.",
            exception.Message);

        Assert.Equal(1, fakeClient.ResponseCallCount);
    }

    private static ManualToolChatService CreateService(
    FakeChatClient fakeClient)
    {
        var tool = new SystemTimeTool(
            TimeProvider.System);

        var function =
            SystemTimeToolDefinition.Create(tool);

        var registry =
            new AiToolRegistry([function]);

        return new ManualToolChatService(
            fakeClient,
            registry,
            new AiSettings());
    }

    private static ChatResponse CreateTextResponse(
        string text)
    {
        return new ChatResponse(
            new ChatMessage(
                ChatRole.Assistant,
                text));
    }

    private static ChatResponse CreateToolResponse(
        params FunctionCallContent[] calls)
    {
        return new ChatResponse(
            new ChatMessage(
                ChatRole.Assistant,
                calls.Cast<AIContent>().ToList()));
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
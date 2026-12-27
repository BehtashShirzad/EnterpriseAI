using EnterpriseAI.Application.AI.Models;
using EnterpriseAI.Application.AI.Models.Tools;
using EnterpriseAI.Infrastructure.AI.Tools.BuiltIn;
using Microsoft.Extensions.AI;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace EnterpriseAI.Tests.Integration;

public sealed class ToolChatEndpointTests
{
    [Fact]
    public async Task Chat_WhenCalculatorRequested_ShouldExecuteTool()
    {
        // Arrange

        var toolCall = new ChatResponse(
            new ChatMessage(
                ChatRole.Assistant,
                [
                    new FunctionCallContent(
                        "call-1",
                        CalculatorToolDefinition.Name,
                        new Dictionary<string, object?>
                        {
                            ["left"] = 125,
                            ["right"] = 48,
                            ["operation"] = "Multiply"
                        })
                ]));

        var finalResponse = new ChatResponse(
            new ChatMessage(
                ChatRole.Assistant,
                "The result is 6000."));

        await using var factory = new ToolChatApiFactory(
            [toolCall, finalResponse]);

        using var client = factory.CreateClient();

        // Act

        using var response = await client.PostAsJsonAsync(
            "/api/tools/chat",
            new AiChatRequest("Calculate 125 multiplied by 48."));

        // Assert HTTP

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<ToolChatResponse>();

        Assert.NotNull(result);

        Assert.Equal(
            "The result is 6000.",
            result.Answer);

        Assert.Equal(
            2,
            factory.FakeClient.ResponseCallCount);

        // Assert actual tool execution

        var secondRequest =
            factory.FakeClient.ReceivedMessageHistory[1];

        var toolResult = Assert.Single(
            secondRequest
                .SelectMany(message => message.Contents)
                .OfType<FunctionResultContent>());

        Assert.Equal("call-1", toolResult.CallId);

        var value = JsonSerializer.SerializeToElement(
            toolResult.Result);

        Assert.Equal(6000m, value.GetDecimal());
    }

    [Fact]
    public async Task Chat_WhenNoToolRequired_ShouldReturnDirectAnswer()
    {
        // Arrange

        var finalResponse = new ChatResponse(
            new ChatMessage(
                ChatRole.Assistant,
                "Dependency injection manages dependencies."));

        await using var factory = new ToolChatApiFactory(
            [finalResponse]);

        using var client = factory.CreateClient();

        // Act

        using var response = await client.PostAsJsonAsync(
            "/api/tools/chat",
            new AiChatRequest("What is dependency injection?"));

        // Assert

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<ToolChatResponse>();

        Assert.NotNull(result);

        Assert.Equal(
            "Dependency injection manages dependencies.",
            result.Answer);

        Assert.Equal(
            1,
            factory.FakeClient.ResponseCallCount);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Chat_WhenMessageIsEmpty_ShouldReturnBadRequest(
        string message)
    {
        // Arrange

        await using var factory =
            new ToolChatApiFactory([]);

        using var client = factory.CreateClient();

        // Act

        using var response = await client.PostAsJsonAsync(
            "/api/tools/chat",
            new AiChatRequest(message));

        // Assert

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        Assert.Equal(
            0,
            factory.FakeClient.ResponseCallCount);
    }

    [Fact]
    public async Task Chat_WhenMessageIsTooLong_ShouldReturnBadRequest()
    {
        await using var factory =
            new ToolChatApiFactory([]);

        using var client = factory.CreateClient();

        var message = new string('A', 10_001);

        using var response = await client.PostAsJsonAsync(
            "/api/tools/chat",
            new AiChatRequest(message));

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        Assert.Equal(
            0,
            factory.FakeClient.ResponseCallCount);
    }
}
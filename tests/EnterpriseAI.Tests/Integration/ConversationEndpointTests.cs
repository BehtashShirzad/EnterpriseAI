using EnterpriseAI.Application.AI.Models;
using EnterpriseAI.Infrastructure.AI;
using Microsoft.Extensions.AI;
using System.Net;
using System.Net.ServerSentEvents;
using System.Text.Json;

namespace EnterpriseAI.Tests.Integration;

public sealed class ConversationEndpointTests
{
    [Fact]
    public async Task CreateConversation_ShouldReturnCreated()
    {
        // Arrange

        await using var factory =
            new EnterpriseAiApiFactory([]);

        using var client = factory.CreateClient();

        // Act

        using var response = await client.PostAsync(
            "/api/conversations",
            content: null);

        // Assert

        Assert.Equal(
            HttpStatusCode.Created,
            response.StatusCode);

        var conversation =
            await response.Content
                .ReadFromJsonAsync<Conversation>();

        Assert.NotNull(conversation);

        Assert.NotEqual(
            Guid.Empty,
            conversation.Id);

        Assert.Equal(0L, conversation.Version);

        Assert.Empty(conversation.Turns);

        Assert.Equal(
            $"/api/conversations/{conversation.Id}",
            response.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task Stream_WhenConversationNotFound_ShouldReturnNotFound()
    {
        // Arrange

        await using var factory =
            new EnterpriseAiApiFactory([]);

        using var client = factory.CreateClient();

        var invalidId = Guid.NewGuid();

        // Act

        using var response = await client.PostAsJsonAsync(
            $"/api/conversations/{invalidId}/stream",
            new AiChatRequest("Hello"));

        // Assert

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    [Fact]
    public async Task Stream_WhenMessageIsEmpty_ShouldReturnBadRequest()
    {
        // Arrange

        await using var factory =
            new EnterpriseAiApiFactory([]);

        using var client = factory.CreateClient();

        var conversation = await CreateConversationAsync(client);

        // Act

        using var response = await client.PostAsJsonAsync(
            $"/api/conversations/{conversation.Id}/stream",
            new AiChatRequest(""));

        // Assert

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task Stream_WhenProviderFails_ShouldReturnSseError()
    {
        // Arrange

        ChatResponseUpdate[] updates =
        [
            new(ChatRole.Assistant, "Hello"),
        new(ChatRole.Assistant, " Behtash"),
        new(ChatRole.Assistant, "!")
        ];

        await using var factory =
            new EnterpriseAiApiFactory(
                updates,
                failAfterUpdates: 2);

        using var client = factory.CreateClient();

        using var cts = new CancellationTokenSource(
            TimeSpan.FromSeconds(30));

        var conversation =
            await CreateConversationAsync(client);

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/conversations/{conversation.Id}/stream")
        {
            Content = JsonContent.Create(
                new AiChatRequest("Hello"))
        };

        request.Headers.Accept.ParseAdd(
            "text/event-stream");

        // Act

        using var response = await client.SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead,
            cts.Token);

        // Assert HTTP

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        Assert.Equal(
            "text/event-stream",
            response.Content.Headers.ContentType?.MediaType);

        await using var stream =
            await response.Content.ReadAsStreamAsync(cts.Token);

        var events = new List<SseItem<string>>();

        await foreach (var item in
            SseParser.Create(stream).EnumerateAsync(cts.Token))
        {
            events.Add(item);
        }

        // Assert SSE protocol

        Assert.Equal(3, events.Count);

        Assert.Equal("delta", events[0].EventType);
        Assert.Equal("delta", events[1].EventType);
        Assert.Equal("error", events[2].EventType);

        Assert.DoesNotContain(
            events,
            x => x.EventType == "completed");

        // Assert error payload

        var error = JsonSerializer.Deserialize<AiChatStreamUpdate>(
            events[^1].Data,
            new JsonSerializerOptions(
                JsonSerializerDefaults.Web));

        Assert.NotNull(error);

        Assert.Equal(AiStreamEventType.Error, error.Type);

        Assert.Equal("STREAM_FAILED", error.ErrorCode);

        // Internal exception must not be exposed.

        Assert.DoesNotContain(
            "Simulated AI provider failure",
            events[^1].Data);

        // Assert persistence

        var saved = await client.GetFromJsonAsync<Conversation>(
            $"/api/conversations/{conversation.Id}");

        Assert.NotNull(saved);
        Assert.Empty(saved.Turns);
        Assert.Equal(0L, saved.Version);
    }

    [Fact]
    public async Task DeleteConversation_ShouldReturnNoContentAndRemoveConversation()
    {
        // Arrange
        await using var factory =
            new EnterpriseAiApiFactory([]);

        using var client = factory.CreateClient();
        var conversation = await CreateConversationAsync(client);
        Assert.NotEqual(Guid.Empty, conversation.Id);
        // Act
        using var response = await client.DeleteAsync($"/api/conversations/{conversation.Id}");
        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        using var getResponse = await client.GetAsync(
     $"/api/conversations/{conversation.Id}");

        Assert.Equal(
            HttpStatusCode.NotFound,
            getResponse.StatusCode);
    }



    [Fact]
    public async Task Stream_WhenSuccessful_ShouldReturnCompletedAndPersistTurn()
    {
        // Arrange

        var usageUpdate = new ChatResponseUpdate();

        usageUpdate.Contents.Add(
            new UsageContent(
                new UsageDetails
                {
                    InputTokenCount = 48,
                    OutputTokenCount = 120
                }));

        ChatResponseUpdate[] updates =
        [
            new(ChatRole.Assistant, "Hello"),
        new(ChatRole.Assistant, " Behtash!"),
        usageUpdate
        ];

        await using var factory =
            new EnterpriseAiApiFactory(updates);

        using var client = factory.CreateClient();

        using var cts = new CancellationTokenSource(
            TimeSpan.FromSeconds(30));

        var conversation =
            await CreateConversationAsync(client);

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/conversations/{conversation.Id}/stream")
        {
            Content = JsonContent.Create(
                new AiChatRequest("Hello"))
        };

        request.Headers.Accept.ParseAdd("text/event-stream");

        // Act

        using var response = await client.SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead,
            cts.Token);

        // Assert HTTP

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        Assert.Equal(
            "text/event-stream",
            response.Content.Headers.ContentType?.MediaType);

        await using var stream =
            await response.Content.ReadAsStreamAsync(cts.Token);

        var events = new List<SseItem<string>>();

        await foreach (var item in
            SseParser.Create(stream).EnumerateAsync(cts.Token))
        {
            events.Add(item);
        }

        // Assert SSE protocol

        Assert.Equal(4, events.Count);

        Assert.Equal("delta", events[0].EventType);
        Assert.Equal("delta", events[1].EventType);
        Assert.Equal("usage", events[2].EventType);
        Assert.Equal("completed", events[3].EventType);

        Assert.DoesNotContain(
            events,
            x => x.EventType == "error");

        // Assert SSE payloads

        var jsonOptions = new JsonSerializerOptions(
            JsonSerializerDefaults.Web);

        var firstDelta =
            JsonSerializer.Deserialize<AiChatStreamUpdate>(
                events[0].Data,
                jsonOptions);

        Assert.NotNull(firstDelta);
        Assert.Equal("Hello", firstDelta.Text);

        var completed =
            JsonSerializer.Deserialize<AiChatStreamUpdate>(
                events[^1].Data,
                jsonOptions);

        Assert.NotNull(completed);

        Assert.Equal(
            AiStreamEventType.Completed,
            completed.Type);

        var metrics = Assert.IsType<AiStreamMetrics>(
            completed.Metrics);

        Assert.Equal(48L, metrics.InputTokens);
        Assert.Equal(120L, metrics.OutputTokens);

        // Assert persistence

        var saved = await client.GetFromJsonAsync<Conversation>(
            $"/api/conversations/{conversation.Id}",
            cts.Token);

        Assert.NotNull(saved);
        Assert.Single(saved.Turns);
        Assert.Equal(1L, saved.Version);

        Assert.Equal(
            "Hello Behtash!",
            saved.Turns[0].AssistantMessage);
    }


    [Fact]
    public async Task Stream_ShouldDeliverFirstEventBeforeInferenceCompletes()
    {
        // Arrange

        var gate = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        ChatResponseUpdate[] updates =
        [
            new(ChatRole.Assistant, "Hello"),
        new(ChatRole.Assistant, " Behtash!")
        ];

        await using var factory =
            new EnterpriseAiApiFactory(
                updates,
                waitAfterFirstUpdate: gate.Task);

        using var client = factory.CreateClient();

        using var cts = new CancellationTokenSource(
            TimeSpan.FromSeconds(30));

        var conversation =
            await CreateConversationAsync(client);

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/conversations/{conversation.Id}/stream")
        {
            Content = JsonContent.Create(
                new AiChatRequest("Hello"))
        };

        request.Headers.Accept.ParseAdd("text/event-stream");

        try
        {
            // Act

            using var response = await client.SendAsync(
                request,
                HttpCompletionOption.ResponseHeadersRead,
                cts.Token);

            Assert.Equal(
                HttpStatusCode.OK,
                response.StatusCode);

            await using var stream =
                await response.Content.ReadAsStreamAsync(
                    cts.Token);

            var parser = SseParser.Create(stream);

            await using var enumerator =
                parser.EnumerateAsync(cts.Token)
                    .GetAsyncEnumerator();

            try
            {
                // Assert first event before inference completes.

                Assert.True(await enumerator.MoveNextAsync());

                Assert.Equal(
                    "delta",
                    enumerator.Current.EventType);

                var first = JsonSerializer
                    .Deserialize<AiChatStreamUpdate>(
                        enumerator.Current.Data,
                        new JsonSerializerOptions(
                            JsonSerializerDefaults.Web));

                Assert.NotNull(first);
                Assert.Equal("Hello", first.Text);

                Assert.False(gate.Task.IsCompleted);

                // Release remaining inference.

                gate.SetResult(true);

                Assert.True(await enumerator.MoveNextAsync());

                Assert.Equal(
                    "delta",
                    enumerator.Current.EventType);

                Assert.True(await enumerator.MoveNextAsync());

                Assert.Equal(
                    "completed",
                    enumerator.Current.EventType);

                Assert.False(await enumerator.MoveNextAsync());
            }
            finally
            {
                gate.TrySetResult(true);
            }
        }
        finally
        {
            gate.TrySetResult(true);
        }
    }

    [Fact]
    public async Task Stream_WhenContextBudgetExceeded_ShouldReturnBadRequest()
    {
        // Arrange

        var settings = new AiSettings
        {
            ContextWindowTokens = 512,
            MaxOutputTokens = 128,
            TokenSafetyMargin = 32,
            SystemPrompt = "System"
        };

        await using var factory =
            new EnterpriseAiApiFactory(
                [],
                aiSettings: settings);

        using var client = factory.CreateClient();

        var conversation =
            await CreateConversationAsync(client);

        var oversizedMessage = new string('x', 2000);

        // Act

        using var response = await client.PostAsJsonAsync(
            $"/api/conversations/{conversation.Id}/stream",
            new AiChatRequest(oversizedMessage));

        // Assert

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        var body = await response.Content.ReadAsStringAsync();

        Assert.Contains(
            "Message exceeds the context budget.",
            body);
    }


    private static async Task<Conversation>
    CreateConversationAsync(HttpClient client)
    {
        using var response = await client.PostAsync(
            "/api/conversations",
            null);

        Assert.Equal(
            HttpStatusCode.Created,
            response.StatusCode);

        var conversation =
            await response.Content
                .ReadFromJsonAsync<Conversation>();

        Assert.NotNull(conversation);

        return conversation;
    }
}
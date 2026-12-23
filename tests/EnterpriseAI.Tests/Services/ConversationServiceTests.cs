using EnterpriseAI.Application.AI.Models;
using EnterpriseAI.Infrastructure.AI;
using EnterpriseAI.Infrastructure.AI.Context;
using EnterpriseAI.Infrastructure.AI.Persistence;
using EnterpriseAI.Infrastructure.AI.Services;
using EnterpriseAI.Tests.Fakes;
using Microsoft.Extensions.AI;
using Microsoft.VisualBasic;

namespace EnterpriseAI.Tests.Services
{
    public sealed class ConversationServiceTests
    {
        [Fact]
        public async Task Stream_WhenSuccessful_ShouldPersistCompleteTurn()
        {
            // Arrange

            ChatResponseUpdate[] updates =
            [
                new(ChatRole.Assistant, "Hello"),
            new(ChatRole.Assistant, " Behtash"),
            new(ChatRole.Assistant, "!")
            ];

            using var fakeClient = new FakeChatClient(updates);

            var store = new InMemoryConversationStore();

            var service = CreateService(fakeClient, store);

            var conversation = await store.CreateAsync();

            // Act

            var stream =
                await service.PrepareMessageStreamAsync(
                    conversation.Id,
                    "Say hello to Behtash");

            var events = new List<AiChatStreamUpdate>();

            await foreach (var item in stream)
            {
                events.Add(item);
            }

            var savedConversation =
                await store.GetAsync(conversation.Id);

            // Assert

            Assert.Equal(4, events.Count);

            Assert.All(
                events.Take(3),
                item => Assert.Equal(
                    AiStreamEventType.Delta,
                    item.Type));

            Assert.Equal(
                AiStreamEventType.Completed,
                events[^1].Type);

            Assert.NotNull(savedConversation);

            Assert.Single(savedConversation.Turns);

            Assert.Equal(
                "Hello Behtash!",
                savedConversation.Turns[0].AssistantMessage);

            Assert.Equal(1L, savedConversation.Version);

            Assert.Equal(1, fakeClient.StreamingCallCount);

            Assert.True(fakeClient.EnumerationDisposed);
        }



        [Fact]
        public async Task Stream_WhenUsageReported_ShouldIncludeMetrics()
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
            new(ChatRole.Assistant, " Behtash"),
            new(ChatRole.Assistant, "!"),
            usageUpdate
         ];

           

            using var fakeClient = new FakeChatClient(updates);

            var store = new InMemoryConversationStore();

            var service = CreateService(fakeClient, store);

            var conversation = await store.CreateAsync();
            // Act
            var stream =
               await service.PrepareMessageStreamAsync(
                   conversation.Id,
                   "Say hello to Behtash");

            var events = new List<AiChatStreamUpdate>();

            await foreach (var item in stream)
            {
                events.Add(item);
            }

            // Assert

            Assert.Equal(5, events.Count);

            var usageEvent = Assert.Single(
                events.Where(x =>
                    x.Type == AiStreamEventType.Usage));

            Assert.Equal(48L, usageEvent.InputTokens);
            Assert.Equal(120L, usageEvent.OutputTokens);

            var completedEvent = events[^1];

            Assert.Equal(
                AiStreamEventType.Completed,
                completedEvent.Type);

            var metrics = Assert.IsType<AiStreamMetrics>(
                completedEvent.Metrics);

            Assert.Equal(48L, metrics.InputTokens);
            Assert.Equal(120L, metrics.OutputTokens);

            Assert.NotNull(metrics.TimeToFirstTextMs);

            Assert.True(metrics.TimeToFirstTextMs.Value >= 0);

            Assert.True(
                metrics.InferenceLatencyMs >=
                metrics.TimeToFirstTextMs.Value);

            Assert.True(metrics.PersistenceLatencyMs >= 0);

            Assert.True(
                metrics.TotalLatencyMs >=
                metrics.InferenceLatencyMs);
        }

        [Fact]
        public async Task Stream_WhenUsageNotReported_ShouldKeepTokensNull()
        {
            ChatResponseUpdate[] updates =
            [
                new(ChatRole.Assistant, "Hello")
            ];
            using var fakeClient = new FakeChatClient(updates);

            var store = new InMemoryConversationStore();

            var service = CreateService(fakeClient, store);
            var conversation = await store.CreateAsync();
            //Act
            var stream =
             await service.PrepareMessageStreamAsync(
                 conversation.Id,
                 "Say hello to Behtash");

            var events = new List<AiChatStreamUpdate>();

            await foreach (var item in stream)
            {
                events.Add(item);
            }
            var completed = events[^1];
            Assert.Equal(2, events.Count);

            Assert.Equal(
                AiStreamEventType.Delta,
                events[0].Type);

            Assert.Equal(
                "Hello",
                events[0].Text);
            Assert.Equal(
                AiStreamEventType.Completed,
                completed.Type);

            var metrics = Assert.IsType<AiStreamMetrics>(
                completed.Metrics);

            Assert.Null(metrics.InputTokens);
            Assert.Null(metrics.OutputTokens);
            Assert.Null(metrics.TokensPerSecond);

            Assert.DoesNotContain(
                events,
                x => x.Type == AiStreamEventType.Usage);
        }

        [Fact]
        public async Task Prepare_WhenConversationNotFound_ShouldThrow()
        {
            // Arrange

            using var fakeClient = new FakeChatClient([]);

            var store = new InMemoryConversationStore();

            var service = CreateService(fakeClient, store);

            var invalidId = Guid.NewGuid();

            // Act & Assert

            await Assert.ThrowsAsync<ConversationNotFoundException>(
                () => service.PrepareMessageStreamAsync(
                    invalidId,
                    "Hello"));

            Assert.Equal(0, fakeClient.StreamingCallCount);
        }
        [Fact]
        public async Task Prepare_ShouldNotExecuteInferenceBeforeEnumeration()
        {
            // Arrange

            ChatResponseUpdate[] updates =
            [
                new(ChatRole.Assistant, "Hello")
            ];

            using var fakeClient = new FakeChatClient(updates);

            var store = new InMemoryConversationStore();

            var service = CreateService(fakeClient, store);

            var conversation = await store.CreateAsync();

            // Act

            var stream =
                await service.PrepareMessageStreamAsync(
                    conversation.Id,
                    "Hello");

            // Assert before enumeration

            Assert.Equal(0, fakeClient.StreamingCallCount);

            await using var enumerator =
                stream.GetAsyncEnumerator();

            Assert.Equal(0, fakeClient.StreamingCallCount);

            // Start enumeration

            Assert.True(await enumerator.MoveNextAsync());

            Assert.Equal(1, fakeClient.StreamingCallCount);

            Assert.Equal(
                AiStreamEventType.Delta,
                enumerator.Current.Type);

            Assert.Equal("Hello", enumerator.Current.Text);
        }
        private static ConversationService CreateService(
    FakeChatClient fakeClient,
    InMemoryConversationStore store)
        {
            var settings = new AiSettings();

            var contextBuilder =
                new ConversationContextBuilder(
                    new TokenEstimator(),
                    settings);

            return new ConversationService(
                fakeClient,
                store,
                contextBuilder,
                settings);
        }
    }
}

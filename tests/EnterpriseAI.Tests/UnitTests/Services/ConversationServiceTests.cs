using EnterpriseAI.Application.AI.Models;
using EnterpriseAI.Infrastructure.AI;
using EnterpriseAI.Infrastructure.AI.Context;
using EnterpriseAI.Infrastructure.AI.Persistence;
using EnterpriseAI.Infrastructure.AI.Services;
using EnterpriseAI.Tests.Fakes;
using Microsoft.Extensions.AI;

namespace EnterpriseAI.Tests.UnnitTests.Services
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
            events,
            x => x.Type == AiStreamEventType.Usage);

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


        [Fact]
        public async Task Stream_WhenResponseIsEmpty_ShouldNotPersistTurn()
        {
            // Arrange

            using var fakeClient = new FakeChatClient([]);

            var store = new InMemoryConversationStore();

            var service = CreateService(fakeClient, store);

            var conversation = await store.CreateAsync();

            var stream =
                await service.PrepareMessageStreamAsync(
                    conversation.Id,
                    "Hello");

            // Act & Assert

            await Assert.ThrowsAsync<InvalidOperationException>(
                async () =>
                {
                    await foreach (var item in stream)
                    {
                    }
                });

            var saved = await store.GetAsync(conversation.Id);

            Assert.NotNull(saved);
            Assert.Empty(saved.Turns);
            Assert.Equal(0L, saved.Version);
            Assert.True(fakeClient.EnumerationDisposed);
        }

        [Fact]
        public async Task Stream_WhenProviderFails_ShouldNotPersistPartialTurn()
        {
            // Arrange

            ChatResponseUpdate[] updates =
            [
                new(ChatRole.Assistant, "Hello"),
        new(ChatRole.Assistant, " Behtash"),
        new(ChatRole.Assistant, "!")
            ];

            using var fakeClient = new FakeChatClient(
                updates,
                failAfterUpdates: 2);

            var store = new InMemoryConversationStore();

            var service = CreateService(fakeClient, store);

            var conversation = await store.CreateAsync();

            var stream =
                await service.PrepareMessageStreamAsync(
                    conversation.Id,
                    "Hello");

            var events = new List<AiChatStreamUpdate>();

            // Act & Assert

            await Assert.ThrowsAsync<InvalidOperationException>(
                async () =>
                {
                    await foreach (var item in stream)
                    {
                        events.Add(item);
                    }
                });

            Assert.Equal(2, events.Count);

            Assert.All(
                events,
                item => Assert.Equal(
                    AiStreamEventType.Delta,
                    item.Type));

            var saved = await store.GetAsync(conversation.Id);

            Assert.NotNull(saved);
            Assert.Empty(saved.Turns);
            Assert.Equal(0L, saved.Version);

            Assert.True(fakeClient.EnumerationDisposed);
        }

        [Fact]
        public async Task Stream_WhenCancelled_ShouldNotPersistPartialTurn()
        {
            // Arrange

            ChatResponseUpdate[] updates =
            [
                new(ChatRole.Assistant, "Hello"),
        new(ChatRole.Assistant, " Behtash"),
        new(ChatRole.Assistant, "!")
            ];

            using var fakeClient = new FakeChatClient(updates);

            using var cts = new CancellationTokenSource();

            var store = new InMemoryConversationStore();

            var service = CreateService(fakeClient, store);

            var conversation = await store.CreateAsync();

            var stream =
                await service.PrepareMessageStreamAsync(
                    conversation.Id,
                    "Hello",
                    cts.Token);

            // Act

            await using (var enumerator =
                stream.GetAsyncEnumerator(cts.Token))
            {
                Assert.True(await enumerator.MoveNextAsync());

                Assert.Equal(
                    AiStreamEventType.Delta,
                    enumerator.Current.Type);

                cts.Cancel();

                // Assert

                await Assert.ThrowsAnyAsync<OperationCanceledException>(
                    async () =>
                    {
                        await enumerator.MoveNextAsync();
                    });
            }

            var saved = await store.GetAsync(conversation.Id);

            Assert.NotNull(saved);
            Assert.Empty(saved.Turns);
            Assert.Equal(0L, saved.Version);

            Assert.True(fakeClient.EnumerationDisposed);
        }


        [Fact]
        public async Task Stream_WhenDisposedEarly_ShouldReleaseResources()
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

            var stream =
                await service.PrepareMessageStreamAsync(
                    conversation.Id,
                    "Hello");

            // Act

            await using (var enumerator = stream.GetAsyncEnumerator())
            {
                Assert.True(await enumerator.MoveNextAsync());

                Assert.Equal(
                    AiStreamEventType.Delta,
                    enumerator.Current.Type);

                // Exit without consuming the remaining stream.
            }

            // Assert

            Assert.True(fakeClient.EnumerationDisposed);

            var saved = await store.GetAsync(conversation.Id);

            Assert.NotNull(saved);
            Assert.Empty(saved.Turns);
            Assert.Equal(0L, saved.Version);
        }

        [Fact]
        public async Task Stream_WhenConversationVersionConflicts_ShouldReturnError()
        {
            // Arrange

            using var fakeClientA = new FakeChatClient(
                [new(ChatRole.Assistant, "Answer A")]);

            using var fakeClientB = new FakeChatClient(
                [new(ChatRole.Assistant, "Answer B")]);

            var store = new InMemoryConversationStore();

            var serviceA = CreateService(fakeClientA, store);
            var serviceB = CreateService(fakeClientB, store);

            var conversation = await store.CreateAsync();

            var streamA =
                await serviceA.PrepareMessageStreamAsync(
                    conversation.Id,
                    "Message A");

            var streamB =
                await serviceB.PrepareMessageStreamAsync(
                    conversation.Id,
                    "Message B");

            // Both streams have captured version 0.

            // Act

            var eventsA = await CollectEventsAsync(streamA);

            var eventsB = await CollectEventsAsync(streamB);

            // Assert

            Assert.Equal(
                AiStreamEventType.Completed,
                eventsA[^1].Type);

            Assert.Equal(
                AiStreamEventType.Error,
                eventsB[^1].Type);

            Assert.Equal(
                "CONVERSATION_CONFLICT",
                eventsB[^1].ErrorCode);

            Assert.DoesNotContain(
                eventsB,
                x => x.Type == AiStreamEventType.Completed);

            var saved = await store.GetAsync(conversation.Id);

            Assert.NotNull(saved);
            Assert.Single(saved.Turns);
            Assert.Equal(1L, saved.Version);

            Assert.Equal(
                "Answer A",
                saved.Turns[0].AssistantMessage);
        }

        [Fact]
        public async Task Stream_ShouldIncludeConversationHistoryInContext()
        {
            // Arrange

            using var fakeClient = new FakeChatClient(
                [new(ChatRole.Assistant, "Your name is Behtash.")]);

            var store = new InMemoryConversationStore();

            var service = CreateService(fakeClient, store);

            var conversation = await store.CreateAsync();

            var previousTurn = new ConversationTurn(
                "My name is Behtash.",
                "Nice to meet you.",
                DateTimeOffset.UtcNow);

            var seeded = await store.TryAppendTurnAsync(
                conversation.Id,
                conversation.Version,
                previousTurn);

            Assert.True(seeded);

            // Act

            var stream =
                await service.PrepareMessageStreamAsync(
                    conversation.Id,
                    "What is my name?");

            await CollectEventsAsync(stream);

            // Assert

            var messages = fakeClient.ReceivedMessages;

            Assert.NotNull(fakeClient.ReceivedOptions);

            Assert.Equal(
                new AiSettings().Temperature,
                fakeClient.ReceivedOptions.Temperature);

            Assert.Equal(
                new AiSettings().MaxOutputTokens,
                fakeClient.ReceivedOptions.MaxOutputTokens);
            Assert.NotNull(messages);
            Assert.Equal(4, messages.Count);

            Assert.Equal(ChatRole.System, messages[0].Role);

            Assert.Equal(ChatRole.User, messages[1].Role);
            Assert.Equal("My name is Behtash.", messages[1].Text);

            Assert.Equal(ChatRole.Assistant, messages[2].Role);
            Assert.Equal("Nice to meet you.", messages[2].Text);

            Assert.Equal(ChatRole.User, messages[3].Role);
            Assert.Equal("What is my name?", messages[3].Text);

            Assert.NotNull(fakeClient.ReceivedOptions);
        }
        private static async Task<List<AiChatStreamUpdate>>
    CollectEventsAsync(
        IAsyncEnumerable<AiChatStreamUpdate> stream)
        {
            var events = new List<AiChatStreamUpdate>();

            await foreach (var item in stream)
            {
                events.Add(item);
            }

            return events;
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

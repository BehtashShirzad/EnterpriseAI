using EnterpriseAI.Application.AI.Models;
using EnterpriseAI.Infrastructure.AI.Persistence;
using Xunit;

namespace EnterpriseAI.Tests;

public sealed class ConversationStoreTests
{
    [Fact]
    public async Task Append_IncrementsVersion()
    {
        var store = new InMemoryConversationStore();

        var conversation = await store.CreateAsync();

        var turn = new ConversationTurn(
            "Hello",
            "Hi",
            DateTimeOffset.UtcNow);

        bool saved = await store.TryAppendTurnAsync(
            conversation.Id,
            conversation.Version,
            turn);

        var updated = await store.GetAsync(
            conversation.Id);

        Assert.True(saved);
        Assert.NotNull(updated);
        Assert.Equal(1L, updated.Version);
        Assert.Single(updated.Turns);
    }

    [Fact]
    public async Task Append_RejectsConcurrentUpdates()
    {
        var store = new InMemoryConversationStore();

        var conversation = await store.CreateAsync();

        var turnA = new ConversationTurn(
            "Message A", "Answer A",
            DateTimeOffset.UtcNow);

        var turnB = new ConversationTurn(
            "Message B", "Answer B",
            DateTimeOffset.UtcNow);

        var results = await Task.WhenAll(
            Task.Run(() => store.TryAppendTurnAsync(
                conversation.Id, 0, turnA)),

            Task.Run(() => store.TryAppendTurnAsync(
                conversation.Id, 0, turnB)));

        Assert.Single(results.Where(x => x));

        var updated = await store.GetAsync(
            conversation.Id);

        Assert.NotNull(updated);
        Assert.Single(updated.Turns);
        Assert.Equal(1L, updated.Version);
    }

    [Fact]
    public async Task Delete_RemovesConversation()
    {
        var store = new InMemoryConversationStore();

        var conversation = await store.CreateAsync();

        bool deleted = await store.DeleteAsync(
            conversation.Id);

        var result = await store.GetAsync(
            conversation.Id);

        Assert.True(deleted);
        Assert.Null(result);
    }
}
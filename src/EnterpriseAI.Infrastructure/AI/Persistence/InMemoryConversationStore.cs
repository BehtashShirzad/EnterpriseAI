using System.Collections.Concurrent;
using EnterpriseAI.Application.AI.Interfaces;
using EnterpriseAI.Application.AI.Models;

namespace EnterpriseAI.Infrastructure.AI.Persistence;

public sealed class InMemoryConversationStore
    : IConversationStore
{
    private readonly ConcurrentDictionary<Guid, Conversation>
        _conversations = new();

    public Task<Conversation> CreateAsync(
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var now = DateTimeOffset.UtcNow;

        var conversation = new Conversation(
            Id: Guid.NewGuid(),
            Version: 0,
            CreatedAt: now,
            UpdatedAt: now,
            Turns: Array.Empty<ConversationTurn>());

        if (!_conversations.TryAdd(
                conversation.Id, conversation))
        {
            throw new InvalidOperationException(
                "Could not create conversation.");
        }

        return Task.FromResult(conversation);
    }

    public Task<Conversation?> GetAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        _conversations.TryGetValue(
            id, out var conversation);

        return Task.FromResult<Conversation?>(conversation);
    }

    public Task<bool> TryAppendTurnAsync(
        Guid id,
        long expectedVersion,
        ConversationTurn turn,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!_conversations.TryGetValue(id, out var current)
            || current.Version != expectedVersion)
        {
            return Task.FromResult(false);
        }

        var updatedTurns = current.Turns
            .Append(turn)
            .ToArray();

        var updated = current with
        {
            Version = current.Version + 1,
            UpdatedAt = DateTimeOffset.UtcNow,
            Turns = Array.AsReadOnly(updatedTurns)
        };

        bool succeeded = _conversations.TryUpdate(
            id, updated, current);

        return Task.FromResult(succeeded);
    }

    public Task<bool> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return Task.FromResult(
            _conversations.TryRemove(id, out _));
    }
}
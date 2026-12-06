namespace EnterpriseAI.Application.AI.Models;

public sealed class ConversationNotFoundException(Guid id)
    : Exception($"Conversation {id} was not found.")
{
}

public sealed class ConversationConflictException(Guid id)
    : Exception($"Conversation {id} was modified concurrently.")
{
}
namespace EnterpriseAI.Application.AI.Models;

public sealed class ConversationNotFoundException(Guid id)
    : Exception($"Conversation {id} was not found.")
{
}
 
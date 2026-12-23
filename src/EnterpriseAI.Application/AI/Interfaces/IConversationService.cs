using EnterpriseAI.Application.AI.Models;

namespace EnterpriseAI.Application.AI.Interfaces;

public interface IConversationService
{
    Task<IAsyncEnumerable<AiChatStreamUpdate>>
    PrepareMessageStreamAsync(
        Guid conversationId,
        string message,
        CancellationToken cancellationToken = default);
}
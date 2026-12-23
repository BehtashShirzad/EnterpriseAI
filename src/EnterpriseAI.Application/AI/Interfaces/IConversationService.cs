using EnterpriseAI.Application.AI.Models;

namespace EnterpriseAI.Application.AI.Interfaces;

public interface IConversationService
{
    Task<AiChatResponse> SendMessageAsync(
        Guid conversationId,
        string message,
        CancellationToken cancellationToken = default);
    IAsyncEnumerable<AiChatResponse>  SendMessageStreamAsync(
      Guid conversationId,
      string message,
      CancellationToken cancellationToken = default);
}
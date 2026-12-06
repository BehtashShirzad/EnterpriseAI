using EnterpriseAI.Application.AI.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace EnterpriseAI.Application.AI.Interfaces
{
    public interface IConversationStore
    {
        Task<Conversation> CreateAsync(
            CancellationToken cancellationToken = default);

        Task<Conversation?> GetAsync(
            Guid id,
            CancellationToken cancellationToken = default);

        Task<bool> TryAppendTurnAsync(
            Guid id,
            long expectedVersion,
            ConversationTurn turn,
            CancellationToken cancellationToken = default);

        Task<bool> DeleteAsync(
            Guid id,
            CancellationToken cancellationToken = default);
    }
}

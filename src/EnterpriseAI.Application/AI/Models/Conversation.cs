using System;
using System.Collections.Generic;
using System.Text;

namespace EnterpriseAI.Application.AI.Models
{
    public sealed record Conversation(
    Guid Id,
    long Version,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<ConversationTurn> Turns);
}

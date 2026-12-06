using System;
using System.Collections.Generic;
using System.Text;

namespace EnterpriseAI.Application.AI.Models
{
    public sealed record ConversationTurn(
     string UserMessage,
     string AssistantMessage,
     DateTimeOffset CreatedAt);
}

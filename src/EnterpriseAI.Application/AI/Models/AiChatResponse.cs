using System;
using System.Collections.Generic;
using System.Text;

namespace EnterpriseAI.Application.AI.Models
{
    public sealed record AiChatResponse(
     string Answer,
     string? Model,
     int? InputTokens,
     int? OutputTokens);
}

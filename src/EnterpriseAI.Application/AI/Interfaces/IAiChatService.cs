using EnterpriseAI.Application.AI.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace EnterpriseAI.Application.AI.Interfaces
{
    public interface IAiChatService
    {
        Task<AiChatResponse> ChatAsync(
        AiChatRequest request,
       CancellationToken cancellationToken = default);
    }
}

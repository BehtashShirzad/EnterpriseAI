using System;
using System.Collections.Generic;
using System.Text;

namespace EnterpriseAI.Application.AI.Interfaces
{
    public interface IToolChatService
    {
        Task<string> GetResponseAsync(
            string message,
            CancellationToken cancellationToken = default);
    }
}

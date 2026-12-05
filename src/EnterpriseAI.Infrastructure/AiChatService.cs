using EnterpriseAI.Application.Abstractions.Contracts;
using Microsoft.Extensions.AI;
using System;
using System.Collections.Generic;
using System.Text;

namespace EnterpriseAI.Infrastructure
{
    internal class AiChatService(IChatClient chatClient): IAiChatService
    {
        readonly IChatClient _chatClient = chatClient;

    }
}

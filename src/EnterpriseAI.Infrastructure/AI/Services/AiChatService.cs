using EnterpriseAI.Application.AI.Interfaces;
using EnterpriseAI.Application.AI.Models;
using EnterpriseAI.Infrastructure.AI;
using Microsoft.Extensions.AI;
using System;
using System.Collections.Generic;
using System.Text;

namespace EnterpriseAI.Infrastructure.AI.Services
{
    public sealed class AiChatService(
     IChatClient chatClient,
     AiSettings settings) : IAiChatService
    {
        public async Task<AiChatResponse> ChatAsync(
            AiChatRequest request,
            CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(
                request.Message);

            ChatMessage[] messages =
            [
                new ChatMessage(
                ChatRole.System,
                """
                You are an enterprise AI assistant.
                Provide accurate, concise and professional answers.
                If you do not know the answer, say so.
                """),

            new ChatMessage(
                ChatRole.User,
                request.Message)
            ];

            var options = new ChatOptions
            {
                Temperature = settings.Temperature,
                MaxOutputTokens = settings.MaxOutputTokens
            };

            ChatResponse response =
                await chatClient.GetResponseAsync(
                    messages,
                    options,
                    cancellationToken);

            return new AiChatResponse(
                Answer: response.Text,
                Model: response.ModelId ?? settings.Model,
                InputTokens: ToInt(response.Usage?.InputTokenCount),
                OutputTokens: ToInt(response.Usage?.OutputTokenCount));
        }

        private static int? ToInt(long? value) =>
            value is >= 0 and <= int.MaxValue
                ? (int)value.Value
                : null;
    }
}

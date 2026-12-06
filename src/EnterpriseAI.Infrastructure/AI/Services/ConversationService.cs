using EnterpriseAI.Application.AI.Interfaces;
using EnterpriseAI.Application.AI.Models;
using EnterpriseAI.Infrastructure.AI.Context;
using Microsoft.Extensions.AI;

namespace EnterpriseAI.Infrastructure.AI.Services;

public sealed class ConversationService(
    IChatClient chatClient,
    IConversationStore conversationStore,
    ConversationContextBuilder contextBuilder,
    AiSettings settings)
    : IConversationService
{
    public async Task<AiChatResponse> SendMessageAsync(
        Guid conversationId,
        string message,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(message);

        var conversation =
            await conversationStore.GetAsync(
                conversationId,
                cancellationToken)
            ?? throw new ConversationNotFoundException(
                conversationId);

        var messages = contextBuilder.Build(
            conversation.Turns,
            message);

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

        if (string.IsNullOrWhiteSpace(response.Text))
        {
            throw new InvalidOperationException(
                "The AI provider returned an empty answer.");
        }

        var turn = new ConversationTurn(
            UserMessage: message,
            AssistantMessage: response.Text,
            CreatedAt: DateTimeOffset.UtcNow);

        bool saved =
            await conversationStore.TryAppendTurnAsync(
                conversationId,
                conversation.Version,
                turn,
                cancellationToken);

        if (!saved)
        {
            throw new ConversationConflictException(
                conversationId);
        }

        return new AiChatResponse(
            Answer: response.Text,
            Model: response.ModelId ?? settings.Model,
            InputTokens: ToInt(
                response.Usage?.InputTokenCount),
            OutputTokens: ToInt(
                response.Usage?.OutputTokenCount));
    }

    private static int? ToInt(long? value) =>
        value is >= 0 and <= int.MaxValue
            ? (int)value.Value
            : null;
}
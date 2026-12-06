using EnterpriseAI.Application.AI.Models;
using Microsoft.Extensions.AI;

namespace EnterpriseAI.Infrastructure.AI.Context;

public sealed class ConversationContextBuilder(
    TokenEstimator tokenEstimator,
    AiSettings settings)
{
    public IReadOnlyList<ChatMessage> Build(
        IReadOnlyList<ConversationTurn> turns,
        string userMessage)
    {
        int inputBudget =
            settings.ContextWindowTokens
            - settings.MaxOutputTokens
            - settings.TokenSafetyMargin;

        if (inputBudget <= 0)
        {
            throw new InvalidOperationException(
                "Invalid context budget configuration.");
        }

        int usedTokens =
            tokenEstimator.EstimateMessage(
                settings.SystemPrompt)
            + tokenEstimator.EstimateMessage(userMessage);

        if (usedTokens > inputBudget)
        {
            throw new ArgumentException(
                "Message exceeds the available input budget.",
                nameof(userMessage));
        }

        var selectedTurns =
            new Stack<ConversationTurn>();

        for (int i = turns.Count - 1; i >= 0; i--)
        {
            var turn = turns[i];

            int turnTokens =
                tokenEstimator.EstimateMessage(
                    turn.UserMessage)
                + tokenEstimator.EstimateMessage(
                    turn.AssistantMessage);

            if (usedTokens + turnTokens > inputBudget)
            {
                break;
            }

            selectedTurns.Push(turn);

            usedTokens += turnTokens;
        }

        var messages = new List<ChatMessage>
        {
            new(
                ChatRole.System,
                settings.SystemPrompt)
        };

        foreach (var turn in selectedTurns)
        {
            messages.Add(
                new ChatMessage(
                    ChatRole.User,
                    turn.UserMessage));

            messages.Add(
                new ChatMessage(
                    ChatRole.Assistant,
                    turn.AssistantMessage));
        }

        messages.Add(
            new ChatMessage(
                ChatRole.User,
                userMessage));

        return messages.AsReadOnly();
    }
}
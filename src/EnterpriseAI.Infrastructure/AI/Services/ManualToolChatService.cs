using EnterpriseAI.Application.AI.Interfaces;
using EnterpriseAI.Infrastructure.AI.Tools.BuiltIn;
using EnterpriseAI.Infrastructure.AI.Tools.Registry;
using Microsoft.Extensions.AI;

namespace EnterpriseAI.Infrastructure.AI.Services;

public sealed class ManualToolChatService(
    IChatClient chatClient,
    IAiToolRegistry toolRegistry,
    AiSettings settings) : IToolChatService
{
    private const int MaxToolRounds = 2;

    public async Task<string> GetResponseAsync(
        string message,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(message);

        cancellationToken.ThrowIfCancellationRequested();

        var messages = new List<ChatMessage>
        {
            new(ChatRole.System, """
                You are an enterprise AI assistant.

                Use the current time tool whenever the user asks
                about the current UTC date or time.

                Never invent current time values.
                """),

            new(ChatRole.User, message)
        };

        if (!toolRegistry.TryGet(
        SystemTimeToolDefinition.Name,
        out var function))
        {
            throw new InvalidOperationException(
                "The current UTC time tool is not registered.");
        }

        var options = new ChatOptions
        {
            Temperature = 0.0f,

            MaxOutputTokens = settings.MaxOutputTokens,

            Reasoning = new ReasoningOptions
            {
                Effort = ReasoningEffort.None
            },

            Tools = [function.AsDeclarationOnly()]
        };

        for (int round = 0; round <= MaxToolRounds; round++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var response = await chatClient.GetResponseAsync(
                messages,
                options,
                cancellationToken);

            var calls = response.Messages
                .SelectMany(x => x.Contents)
                .OfType<FunctionCallContent>()
                .ToArray();

            if (calls.Length == 0)
            {
                if (string.IsNullOrWhiteSpace(response.Text))
                {
                    throw new InvalidOperationException(
                        "The AI provider returned an empty response.");
                }

                return response.Text;
            }

            if (round == MaxToolRounds)
            {
                throw new InvalidOperationException(
                    "The maximum number of tool rounds was exceeded.");
            }

            if (calls.Length != 1)
            {
                throw new InvalidOperationException(
                    "Multiple tool calls are not supported yet.");
            }

            var call = calls[0];

            if (!string.Equals(
                    call.Name,
                    function.Name,
                    StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "The requested tool is not allowed.");
            }

            if (call.Arguments is { Count: > 0 })
            {
                throw new InvalidOperationException(
                    "The requested tool does not accept arguments.");
            }

            messages.AddRange(response.Messages);

            var result = await function.InvokeAsync(
                new AIFunctionArguments(),
                cancellationToken);

            var toolResult = new FunctionResultContent(
                call.CallId,
                result);

            messages.Add(
                new ChatMessage(
                    ChatRole.Tool,
                    [toolResult]));
        }

        throw new InvalidOperationException(
            "Tool execution did not produce a final response.");
    }
}
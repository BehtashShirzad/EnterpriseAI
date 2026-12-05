
using EnterpriseAI.Application.AI.Interfaces;
using EnterpriseAI.Application.AI.Models;

namespace EnterpriseAI.Api.Endpoints;

public static class AiEndpoints
{
    public static IEndpointRouteBuilder MapAiEndpoints(
        this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/ai")
            .WithTags("AI");

        group.MapPost("/chat", ChatAsync)
            .WithName("Chat");

        return app;
    }

    private static async Task<IResult> ChatAsync(
        AiChatRequest request,
        IAiChatService aiChatService,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Message))
        {
            return Results.BadRequest(new
            {
                Error = "Message is required."
            });
        }

        if (request.Message.Length > 10_000)
        {
            return Results.BadRequest(new
            {
                Error = "Message is too long."
            });
        }

        var response = await aiChatService.ChatAsync(
            request,
            cancellationToken);

        return Results.Ok(response);
    }
}
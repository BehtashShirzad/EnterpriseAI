using EnterpriseAI.Application.AI.Interfaces;
using EnterpriseAI.Application.AI.Models;
using EnterpriseAI.Application.AI.Models.Tools;

namespace EnterpriseAI.Api.Endpoints;

public static class ToolChatEndpoints
{
    public static IEndpointRouteBuilder MapToolChatEndpoints(
        this IEndpointRouteBuilder app)
    {
        var group = app
            .MapGroup("/api/tools")
            .WithTags("Tools");

        group.MapPost("/chat", ChatAsync);

        return app;
    }

    private static async Task<IResult> ChatAsync(
        AiChatRequest request,
        IToolChatService service,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Message)
            || request.Message.Length > 10_000)
        {
            return Results.BadRequest(new
            {
                Error = "Invalid message length."
            });
        }

        try
        {
            var answer = await service.GetResponseAsync(
                request.Message,
                cancellationToken);

            return Results.Ok(
                new ToolChatResponse(answer));
        }
        catch (TimeoutException)
        {
            return Results.Problem(
                title: "AI operation timed out.",
                statusCode: StatusCodes.Status504GatewayTimeout);
        }
    }
}
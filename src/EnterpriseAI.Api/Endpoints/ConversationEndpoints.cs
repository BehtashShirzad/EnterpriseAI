using EnterpriseAI.Application.AI.Interfaces;
using EnterpriseAI.Application.AI.Models;
using Microsoft.AspNetCore.Http.HttpResults;
using OllamaSharp.Models.Chat;
using System.Runtime.CompilerServices;

namespace EnterpriseAI.Api.Endpoints;

public static class ConversationEndpoints
{
    public static IEndpointRouteBuilder
        MapConversationEndpoints(
            this IEndpointRouteBuilder app)
    {
        var group = app
            .MapGroup("/api/conversations")
            .WithTags("Conversations");

        group.MapPost("/", CreateAsync);

        group.MapGet("/{id:guid}", GetAsync);

        group.MapPost(
            "/{id:guid}/messages",
            SendMessageAsync);
        group.MapPost(
    "/{id:guid}/stream",
    SendMessageAsyncStream);
        group.MapDelete("/{id:guid}", DeleteAsync);

        return app;
    }

    private static async Task<IResult> CreateAsync(
        IConversationStore store,
        CancellationToken cancellationToken)
    {
        var conversation =
            await store.CreateAsync(cancellationToken);

        return Results.Created(
            $"/api/conversations/{conversation.Id}",
            conversation);
    }

    private static async Task<IResult> GetAsync(
        Guid id,
        IConversationStore store,
        CancellationToken cancellationToken)
    {
        var conversation = await store.GetAsync(
            id, cancellationToken);

        return conversation is null
            ? Results.NotFound()
            : Results.Ok(conversation);
    }

    private static async Task<IResult> SendMessageAsync(
        Guid id,
        AiChatRequest request,
        IConversationService service,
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
            var response =
                await service.SendMessageAsync(
                    id,
                    request.Message,
                    cancellationToken);

            return Results.Ok(response);
        }
        catch (ConversationNotFoundException)
        {
            return Results.NotFound();
        }
        catch (ConversationConflictException)
        {
            return Results.Conflict(new
            {
                Error = "Conversation was modified.",
                Action = "Reload and retry if appropriate."
            });
        }
        catch (ArgumentException ex)
            when (ex.ParamName == "userMessage")
        {
            return Results.BadRequest(new
            {
                Error = "Message exceeds the context budget."
            });
        }
    }

    private static async Task<IResult> SendMessageAsyncStream(
      Guid id,
      AiChatRequest request,
      IConversationService service,
     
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
         return   TypedResults.ServerSentEvents(service.SendMessageStreamAsync(
                       id,
                       request.Message,
                       cancellationToken));
        }
        catch (ConversationNotFoundException)
        {
            return Results.NotFound();
        }
        catch (ConversationConflictException)
        {
            return Results.Conflict(new
            {
                Error = "Conversation was modified.",
                Action = "Reload and retry if appropriate."
            });
        }
        catch (ArgumentException ex)
            when (ex.ParamName == "userMessage")
        {
            return Results.BadRequest(new
            {
                Error = "Message exceeds the context budget."
            });
        }
    }

    private static async Task<IResult> DeleteAsync(
        Guid id,
        IConversationStore store,
        CancellationToken cancellationToken)
    {
        bool deleted = await store.DeleteAsync(
            id, cancellationToken);

        return deleted
            ? Results.NoContent()
            : Results.NotFound();
    }
}
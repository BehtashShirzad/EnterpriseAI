using EnterpriseAI.Application.AI.Interfaces;
using EnterpriseAI.Application.AI.Models;
using System.Net.ServerSentEvents;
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
            var stream =
                await service.PrepareMessageStreamAsync(
                    id,
                    request.Message,
                    cancellationToken);

            return TypedResults.ServerSentEvents(
                MapToSseEventsAsync(
                    stream,
                    cancellationToken));
        }
        catch (ConversationNotFoundException)
        {
            return Results.NotFound();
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


    private static async
        IAsyncEnumerable<SseItem<AiChatStreamUpdate>>
        MapToSseEventsAsync(
            IAsyncEnumerable<AiChatStreamUpdate> stream,
            [EnumeratorCancellation]
        CancellationToken cancellationToken = default)
    {
        await foreach (var item in stream
            .WithCancellation(cancellationToken))
        {
            var eventType = item.Type switch
            {
                AiStreamEventType.Delta => "delta",
                AiStreamEventType.Usage => "usage",
                AiStreamEventType.Completed => "completed",
                AiStreamEventType.Error => "error",

                _ => throw new ArgumentOutOfRangeException(
                    nameof(item.Type))
            };

            yield return new SseItem<AiChatStreamUpdate>(
                item,
                eventType);
        }
    }
}
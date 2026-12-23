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
        ILoggerFactory loggerFactory,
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

        var logger = loggerFactory.CreateLogger(
            nameof(ConversationEndpoints));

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
                    logger,
                    id,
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
        ILogger logger,
        Guid conversationId,
        [EnumeratorCancellation]
        CancellationToken cancellationToken = default)
    {
        await using var enumerator =
            stream.GetAsyncEnumerator(cancellationToken);

        while (true)
        {
            bool hasNext;
            Exception? failure = null;

            SseItem<AiChatStreamUpdate> sseItem = default;
            bool isTerminal = false;

            try
            {
                hasNext = await enumerator.MoveNextAsync();

                if (hasNext)
                {
                    var item = enumerator.Current;

                    var eventType = item.Type switch
                    {
                        AiStreamEventType.Delta => "delta",
                        AiStreamEventType.Usage => "usage",
                        AiStreamEventType.Completed => "completed",
                        AiStreamEventType.Error => "error",

                        _ => throw new ArgumentOutOfRangeException(
                            nameof(item.Type))
                    };

                    sseItem = new SseItem<AiChatStreamUpdate>(
                        item,
                        eventType);

                    isTerminal =
                        item.Type is AiStreamEventType.Completed
                                  or AiStreamEventType.Error;
                }
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                logger.LogDebug(
                    "Streaming cancelled for conversation {ConversationId}",
                    conversationId);

                throw;
            }
            catch (Exception ex)
            {
                failure = ex;
                hasNext = false;
            }

            cancellationToken.ThrowIfCancellationRequested();

            if (failure is not null)
            {
                logger.LogError(
                    failure,
                    "Streaming failed for conversation {ConversationId}",
                    conversationId);

                var error = AiChatStreamUpdate.Error(
                    "STREAM_FAILED",
                    "The response could not be completed.");

                yield return new SseItem<AiChatStreamUpdate>(
                    error,
                    "error");

                yield break;
            }

            if (!hasNext)
            {
                logger.LogWarning(
                    "Stream ended without a terminal event for conversation {ConversationId}",
                    conversationId);

                yield return new SseItem<AiChatStreamUpdate>(
                    AiChatStreamUpdate.Error(
                        "STREAM_INCOMPLETE",
                        "The stream ended unexpectedly."),
                    "error");

                yield break;
            }

            yield return sseItem;

            if (isTerminal)
            {
                yield break;
            }
        }
    }
}
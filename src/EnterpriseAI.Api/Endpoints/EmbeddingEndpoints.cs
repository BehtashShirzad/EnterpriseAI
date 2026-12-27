using EnterpriseAI.Application.AI.Exceptions;
using EnterpriseAI.Application.AI.Interfaces;
using EnterpriseAI.Application.AI.Models.Embeddings;

namespace EnterpriseAI.Api.Endpoints;

public static class EmbeddingEndpoints
{
    public static IEndpointRouteBuilder MapEmbeddingEndpoints(
        this IEndpointRouteBuilder app)
    {
        var group = app
            .MapGroup("/api/embeddings")
            .WithTags("Embeddings");

        group.MapPost("/", GenerateAsync);

        group.MapPost("/batch", GenerateBatchAsync);
        group.MapPost("/similarity", CompareAsync);
        return app;
    }

    private static async Task<IResult> GenerateAsync(
        EmbeddingRequest request,
        IEmbeddingService service,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await service.GenerateAsync(
                request.Text,
                cancellationToken);

            return Results.Ok(result);
        }
        catch (EmbeddingInputException ex)
        {
            return Results.BadRequest(new
            {
                Error = ex.Message
            });
        }
    }

    private static async Task<IResult> GenerateBatchAsync(
        EmbeddingBatchRequest request,
        IEmbeddingService service,
        CancellationToken cancellationToken)
    {
        try
        {
            var results = await service.GenerateBatchAsync(
                request.Texts,
                cancellationToken);

            return Results.Ok(results);
        }
        catch (EmbeddingInputException ex)
        {
            return Results.BadRequest(new
            {
                Error = ex.Message
            });
        }
    }

    private static async Task<IResult> CompareAsync(
    SimilarityRequest request,
    ISemanticSimilarityService service,
    CancellationToken cancellationToken)
    {
        try
        {
            var result = await service.CompareAsync(
                request.Left,
                request.Right,
                cancellationToken);

            return Results.Ok(result);
        }
        catch (EmbeddingInputException ex)
        {
            return Results.BadRequest(new
            {
                Error = ex.Message
            });
        }
    }
}
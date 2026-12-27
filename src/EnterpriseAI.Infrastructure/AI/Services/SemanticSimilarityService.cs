using EnterpriseAI.Application.AI.Interfaces;
using EnterpriseAI.Application.AI.Models.Embeddings;
using EnterpriseAI.Application.AI.Similarity;

namespace EnterpriseAI.Infrastructure.AI.Services;

public sealed class SemanticSimilarityService(
    IEmbeddingService embeddingService)
    : ISemanticSimilarityService
{
    public async Task<SimilarityResponse> CompareAsync(
        string left,
        string right,
        CancellationToken cancellationToken = default)
    {
        var embeddings = await embeddingService.GenerateBatchAsync(
            [left, right],
            cancellationToken);

        var first = embeddings[0];
        var second = embeddings[1];

        if (!string.Equals(
                first.Model,
                second.Model,
                StringComparison.Ordinal)
            || first.Dimensions != second.Dimensions)
        {
            throw new InvalidOperationException(
                "Embeddings are incompatible.");
        }

        var score = CosineSimilarity.Calculate(
            first.Vector.Span,
            second.Vector.Span);

        return new SimilarityResponse(
            Score: score,
            Model: first.Model,
            Dimensions: first.Dimensions);
    }
}
using EnterpriseAI.Application.AI.Models.Embeddings;

namespace EnterpriseAI.Application.AI.Interfaces;

public interface IEmbeddingService
{
    Task<EmbeddingResult> GenerateAsync(
        string text,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<EmbeddingResult>> GenerateBatchAsync(
        IReadOnlyList<string> texts,
        CancellationToken cancellationToken = default);
}
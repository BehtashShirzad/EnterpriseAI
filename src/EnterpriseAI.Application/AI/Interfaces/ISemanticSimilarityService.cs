using EnterpriseAI.Application.AI.Models.Embeddings;

namespace EnterpriseAI.Application.AI.Interfaces;

public interface ISemanticSimilarityService
{
    Task<SimilarityResponse> CompareAsync(
        string left,
        string right,
        CancellationToken cancellationToken = default);
}
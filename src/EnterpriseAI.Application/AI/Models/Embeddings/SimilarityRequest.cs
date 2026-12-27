namespace EnterpriseAI.Application.AI.Models.Embeddings;

public sealed record SimilarityRequest(
    string Left,
    string Right);
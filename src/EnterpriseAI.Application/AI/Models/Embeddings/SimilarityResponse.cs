namespace EnterpriseAI.Application.AI.Models.Embeddings;

public sealed record SimilarityResponse(
    double Score,
    string Model,
    int Dimensions);
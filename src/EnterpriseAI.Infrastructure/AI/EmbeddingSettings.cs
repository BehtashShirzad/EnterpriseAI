namespace EnterpriseAI.Infrastructure.AI;

public sealed class EmbeddingSettings
{
    public const string SectionName = "AI:Embedding";

    public string Model { get; init; } = string.Empty;

    public int Dimensions { get; init; } = 1024;

    public int MaxBatchSize { get; init; } = 32;

    public int MaxInputCharacters { get; init; } = 8000;
}
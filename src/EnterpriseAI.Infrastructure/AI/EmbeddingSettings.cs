namespace EnterpriseAI.Infrastructure.AI;

public sealed class EmbeddingSettings
{
    public const string SectionName = "AI:Embedding";

    public string Model { get; init; } = string.Empty;
}
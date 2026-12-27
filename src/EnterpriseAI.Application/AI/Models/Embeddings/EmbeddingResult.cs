namespace EnterpriseAI.Application.AI.Models.Embeddings;

public sealed record EmbeddingResult(
    ReadOnlyMemory<float> Vector,
    string Model)
{
    public int Dimensions => Vector.Length;
}
using EnterpriseAI.Application.AI.Interfaces;
using EnterpriseAI.Application.AI.Models.Embeddings;
using Microsoft.Extensions.AI;

namespace EnterpriseAI.Infrastructure.AI.Services;

public sealed class EmbeddingService(
    IEmbeddingGenerator<string, Embedding<float>> generator,
    EmbeddingSettings settings)
    : IEmbeddingService
{
    public async Task<EmbeddingResult> GenerateAsync(
        string text,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);

        cancellationToken.ThrowIfCancellationRequested();

        var embedding = await generator.GenerateAsync(
            text,
            cancellationToken: cancellationToken);

        return MapToResult(embedding);
    }

    public async Task<IReadOnlyList<EmbeddingResult>> GenerateBatchAsync(
        IReadOnlyList<string> texts,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(texts);

        cancellationToken.ThrowIfCancellationRequested();

        if (texts.Count == 0)
        {
            return Array.Empty<EmbeddingResult>();
        }

        var inputs = texts.ToArray();

        foreach (var text in inputs)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(
                text,
                nameof(texts));
        }

        var embeddings = await generator.GenerateAsync(
            inputs,
            cancellationToken: cancellationToken);

        if (embeddings.Count != inputs.Length)
        {
            throw new InvalidOperationException(
                "The provider returned an unexpected number of embeddings.");
        }

        return embeddings
            .Select(MapToResult)
            .ToArray();
    }

    private EmbeddingResult MapToResult(
        Embedding<float> embedding)
    {
        if (embedding.Vector.IsEmpty)
        {
            throw new InvalidOperationException(
                "The provider returned an empty embedding.");
        }

        return new EmbeddingResult(
            Vector: embedding.Vector.ToArray(),
            Model: string.IsNullOrWhiteSpace(embedding.ModelId)
                ? settings.Model
                : embedding.ModelId);
    }
}
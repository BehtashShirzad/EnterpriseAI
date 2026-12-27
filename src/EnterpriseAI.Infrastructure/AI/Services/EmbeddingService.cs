using EnterpriseAI.Application.AI.Exceptions;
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
        cancellationToken.ThrowIfCancellationRequested();

        ValidateText(text);

        var embedding = await generator.GenerateAsync(
            text,
            cancellationToken: cancellationToken);

        return MapToResult(embedding);
    }

    public async Task<IReadOnlyList<EmbeddingResult>> GenerateBatchAsync(
        IReadOnlyList<string> texts,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (texts is null)
        {
            throw new EmbeddingInputException(
                "Input texts are required.");
        }

        if (texts.Count > settings.MaxBatchSize)
        {
            throw new EmbeddingInputException(
                "Maximum batch size exceeded.");
        }

        if (texts.Count == 0)
        {
            return Array.Empty<EmbeddingResult>();
        }

        var inputs = texts.ToArray();

        foreach (var text in inputs)
        {
            ValidateText(text);
        }

        var embeddings = await generator.GenerateAsync(
            inputs,
            cancellationToken: cancellationToken);

        if (embeddings.Count != inputs.Length)
        {
            throw new InvalidOperationException(
                "Unexpected number of embeddings.");
        }

        return embeddings
            .Select(MapToResult)
            .ToArray();
    }

    private void ValidateText(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new EmbeddingInputException(
                "Text must not be empty.");
        }

        if (text.Length > settings.MaxInputCharacters)
        {
            throw new EmbeddingInputException(
                "Maximum input length exceeded.");
        }
    }

    private EmbeddingResult MapToResult(
        Embedding<float> embedding)
    {
        if (embedding.Vector.Length != settings.Dimensions)
        {
            throw new InvalidOperationException(
                "Unexpected embedding dimensions.");
        }

        bool hasNonZeroValue = false;

        foreach (var value in embedding.Vector.Span)
        {
            if (!float.IsFinite(value))
            {
                throw new InvalidOperationException(
                    "Embedding contains invalid values.");
            }

            hasNonZeroValue |= value != 0f;
        }

        if (!hasNonZeroValue)
        {
            throw new InvalidOperationException(
                "The provider returned a zero vector.");
        }

        return new EmbeddingResult(
            Vector: embedding.Vector.ToArray(),
            Model: string.IsNullOrWhiteSpace(embedding.ModelId)
                ? settings.Model
                : embedding.ModelId);
    }
}
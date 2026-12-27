namespace EnterpriseAI.Application.AI.Exceptions;

public sealed class EmbeddingInputException(string message)
    : ArgumentException(message);
namespace EnterpriseAI.Application.AI.Models;

public sealed record AiChatStreamUpdate(
    AiStreamEventType Type,
    string? Text = null,
    string? Model = null,
    long? InputTokens = null,
    long? OutputTokens = null,
    string? ErrorCode = null,
    string? ErrorMessage = null,
    AiStreamMetrics? Metrics = null)
{
    public static AiChatStreamUpdate Delta(
        string text, string? model = null)
        => new(AiStreamEventType.Delta,
            Text: text,
            Model: model);

    public static AiChatStreamUpdate Usage(
        long? inputTokens,
        long? outputTokens,
        string? model = null)
        => new(AiStreamEventType.Usage,
            Model: model,
            InputTokens: inputTokens,
            OutputTokens: outputTokens);

    public static AiChatStreamUpdate Completed(
    AiStreamMetrics metrics)
    => new(
        AiStreamEventType.Completed,
        Metrics: metrics);

    public static AiChatStreamUpdate Error(
        string code, string message)
        => new(AiStreamEventType.Error,
            ErrorCode: code,
            ErrorMessage: message);
}
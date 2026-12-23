using Microsoft.Extensions.AI;
using System.Runtime.CompilerServices;

namespace EnterpriseAI.Tests.Fakes;

public sealed class FakeChatClient(
    IReadOnlyList<ChatResponseUpdate> updates,
    int? failAfterUpdates = null) : IChatClient
{
    public int StreamingCallCount { get; private set; }

    public bool EnumerationDisposed { get; private set; }

    public IReadOnlyList<ChatMessage>?
        ReceivedMessages
    { get; private set; }

    public ChatOptions?
        ReceivedOptions
    { get; private set; }

    public Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException(
            "This fake supports streaming only.");
    }

    public async IAsyncEnumerable<ChatResponseUpdate>
        GetStreamingResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            [EnumeratorCancellation]
            CancellationToken cancellationToken = default)
    {
        StreamingCallCount++;

        ReceivedMessages = messages.ToArray();
        ReceivedOptions = options;

        try
        {
            for (int i = 0; i <= updates.Count; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (failAfterUpdates == i)
                {
                    throw new InvalidOperationException(
                        "Simulated AI provider failure.");
                }

                if (i == updates.Count)
                {
                    yield break;
                }

                await Task.Yield();

                cancellationToken.ThrowIfCancellationRequested();

                yield return updates[i];
            }
        }
        finally
        {
            EnumerationDisposed = true;
        }
    }

    public object? GetService(
        Type serviceType,
        object? serviceKey = null)
    {
        return serviceKey is null
            && serviceType.IsInstanceOfType(this)
                ? this
                : null;
    }

    public void Dispose()
    {
    }
}
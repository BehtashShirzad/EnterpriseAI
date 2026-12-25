using Microsoft.Extensions.AI;
using System.Runtime.CompilerServices;

namespace EnterpriseAI.Tests.Fakes;

public sealed class FakeChatClient(
    IReadOnlyList<ChatResponseUpdate> updates,
    int? failAfterUpdates = null,
    Task? waitAfterFirstUpdate = null,
    ChatResponse? response = null,
    Exception? responseException = null,
    IReadOnlyList<ChatResponse>? responses = null) : IChatClient
{
    private readonly List<IReadOnlyList<ChatMessage>>
    _receivedMessageHistory = new();

    public IReadOnlyList<IReadOnlyList<ChatMessage>>
        ReceivedMessageHistory =>
            _receivedMessageHistory.AsReadOnly();
    public int StreamingCallCount { get; private set; }
    public int ResponseCallCount { get; private set; }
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
        cancellationToken.ThrowIfCancellationRequested();

        ResponseCallCount++;

        ReceivedMessages = messages.ToArray();
        ReceivedOptions = options;

        _receivedMessageHistory.Add(ReceivedMessages);

        if (responseException is not null)
        {
            return Task.FromException<ChatResponse>(
                responseException);
        }

        if (responses is not null)
        {
            int index = ResponseCallCount - 1;

            if (index >= responses.Count)
            {
                return Task.FromException<ChatResponse>(
                    new InvalidOperationException(
                        "No more fake responses are configured."));
            }

            return Task.FromResult(responses[index]);
        }

        if (response is null)
        {
            return Task.FromException<ChatResponse>(
                new InvalidOperationException(
                    "No fake chat response was configured."));
        }

        return Task.FromResult(response);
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
                if (i == 1 && waitAfterFirstUpdate is not null)
                {
                    await waitAfterFirstUpdate.WaitAsync(
                        cancellationToken);
                }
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
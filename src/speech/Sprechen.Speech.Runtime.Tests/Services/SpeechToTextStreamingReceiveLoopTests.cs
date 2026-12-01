using Grpc.Core;
using Sprechen.Proto;
using Sprechen.Speech.Runtime.Tests.TestDoubles;
using GrpcSpeechConversationEvent = Sprechen.Proto.SpeechConversationEventMessage;
using Sprechen.Tests.TestDoubles;

namespace Sprechen.Speech.Runtime.Tests.Services;

public sealed class SpeechToTextStreamingReceiveLoopTests
{
    [Fact]
    public async Task RunAsync_WhenFailedEventArrives_CompletesChannelWithTerminalFailure()
    {
        var browserDebugConsole = await InMemoryBrowserDebugConsole.CreateEnabledAsync();
        var events = new SpeechToTextStreamingEventChannel();
        var loop = CreateReceiveLoop(events, browserDebugConsole);
        var responseReader = SequenceAsyncStreamReader<GrpcSpeechConversationEvent>.RespectingCancellation(new[]
        {
            CreateFailedEvent("provider.failure", "boom")
        });

        var runException = await Assert.ThrowsAsync<InvalidOperationException>(
            () => loop.RunAsync(responseReader, CancellationToken.None));
        var readResult = await ReadEventsAndCaptureExceptionAsync(events.Events);

        Assert.Equal("boom", runException.Message);
        Assert.IsType<SpeechConversationFailedEvent>(Assert.Single(readResult.Events));
        var readException = Assert.IsType<InvalidOperationException>(readResult.Exception);
        Assert.Equal("boom", readException.Message);
        Assert.Contains(
            browserDebugConsole.Entries,
            entry => entry.Contains("speech-conversation: cid=corr-123", StringComparison.Ordinal)
                && entry.Contains("speech-to-conversation-stream failed-event eventCount=1 transcriptCount=0", StringComparison.Ordinal));
    }

    [Fact]
    public async Task RunAsync_WhenRpcFailureOccurs_CompletesChannelWithMappedSpeechError()
    {
        var browserDebugConsole = await InMemoryBrowserDebugConsole.CreateEnabledAsync();
        var events = new SpeechToTextStreamingEventChannel();
        var loop = CreateReceiveLoop(events, browserDebugConsole);
        var responseReader = SequenceAsyncStreamReader<GrpcSpeechConversationEvent>.RespectingCancellation(
            Array.Empty<GrpcSpeechConversationEvent>(),
            new RpcException(new Status(StatusCode.Unavailable, "offline")));

        var runException = await Assert.ThrowsAsync<SpeechErrorException>(
            () => loop.RunAsync(responseReader, CancellationToken.None));
        var readResult = await ReadEventsAndCaptureExceptionAsync(events.Events);

        Assert.Equal(SpeechErrorCode.Unspecified, runException.ErrorCode);
        Assert.Empty(readResult.Events);
        var readException = Assert.IsType<SpeechErrorException>(readResult.Exception);
        Assert.Equal(SpeechErrorCode.Unspecified, readException.ErrorCode);
        Assert.Contains(
            browserDebugConsole.Entries,
            entry => entry.Contains("speech-conversation: cid=corr-123", StringComparison.Ordinal)
                && entry.Contains("speech-to-conversation-stream failed statusCode=Unavailable eventCount=0 transcriptCount=0", StringComparison.Ordinal));
    }

    private static SpeechConversationEventMessage CreateFailedEvent(string errorCode, string detail)
    {
        return new SpeechConversationEventMessage
        {
            ConversationFailed = new SpeechConversationFailed
            {
                ErrorCode = errorCode,
                Detail = detail
            }
        };
    }

    private static async Task<SpeechToTextStreamingReadEventsResult> ReadEventsAndCaptureExceptionAsync(IAsyncEnumerable<SpeechConversationEvent> events)
    {
        var emittedEvents = new List<SpeechConversationEvent>();
        try
        {
            await foreach (var conversationEvent in events)
            {
                emittedEvents.Add(conversationEvent);
            }

            return new SpeechToTextStreamingReadEventsResult(emittedEvents, Exception: null);
        }
        catch (Exception ex)
        {
            return new SpeechToTextStreamingReadEventsResult(emittedEvents, ex);
        }
    }

    private static SpeechToTextStreamingReceiveLoop CreateReceiveLoop(
        SpeechToTextStreamingEventChannel events,
        InMemoryBrowserDebugConsole browserDebugConsole)
    {
        var trace = SpeechStreamingTestFixture.CreateTrace(browserDebugConsole);
        return new SpeechToTextStreamingReceiveLoop(
            events,
            new SpeechToTextStreamingSessionTrace(trace, "corr-123", "de"),
            CancellationToken.None);
    }
}

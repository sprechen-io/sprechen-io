using Grpc.Core;
using Sprechen.Proto;
using Moq;
using Sprechen.Speech.App.Contracts.Services;
using Sprechen.Speech.Runtime.Tests.TestDoubles;
using Sprechen.Speech.Tests.TestDoubles;
using static Sprechen.Speech.Runtime.Tests.Services.SpeechStreamingTestFixture;
using GrpcSpeechConversationEvent = Sprechen.Proto.SpeechConversationEventMessage;

namespace Sprechen.Speech.Runtime.Tests.Services;

public sealed class SpeechToTextStreamingSessionTests
{
    private static readonly SpeechToTextStreamingSession.RequestMetadata Request = new("de", "corr-123");

    [Fact]
    public async Task Events_WhenServerSendsMultipleTranscripts_YieldsThemInOrderWithoutDropping()
    {
        await using var chunkSource = CreatePcmChunkSource();
        var requestWriter = new CollectingClientStreamWriter<AudioChunk>();
        using var call = CreateSpeechCall(
            requestWriter,
            CreateTranscriptUpdate(" first "),
            CreateTranscriptFinalized("second"));

        await using var session = CreateSession(chunkSource, call);
        var eventsTask = ReadEventsAsync(session);
        chunkSource.PushChunk(new byte[] { 1, 2, 3 });
        chunkSource.Complete();

        await session.StopAsync(CancellationToken.None);

        var events = await eventsTask;

        Assert.Equal(2, events.Count);
        var update = Assert.IsType<SpeechConversationTranscriptUpdateEvent>(events[0]);
        Assert.Equal(" first ", update.Transcript);
        var finalTranscript = Assert.IsType<SpeechConversationTranscriptFinalizedEvent>(events[1]);
        Assert.Equal("second", finalTranscript.Transcript);

        Assert.True(requestWriter.Completed);
        Assert.Single(requestWriter.Messages);
        Assert.Equal("de", requestWriter.Messages[0].LanguageCode);
        Assert.Equal(1, chunkSource.StopCallCount);
    }

    [Fact]
    public async Task Events_WhenResponseStreamIsCancelled_CompletesWithoutThrowing()
    {
        await using var chunkSource = CreatePcmChunkSource();
        var requestWriter = new CollectingClientStreamWriter<AudioChunk>();

        var responseReader = new Mock<IAsyncStreamReader<GrpcSpeechConversationEvent>>(MockBehavior.Strict);
        responseReader
            .Setup(r => r.MoveNext(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new RpcException(new Status(StatusCode.Cancelled, "cancelled")));

        using var call = CreateSpeechCall(requestWriter, responseReader.Object);

        var browserDebugConsole = await InMemoryBrowserDebugConsole.CreateEnabledAsync();

        await using var session = CreateSession(chunkSource, call, browserDebugConsole);
        chunkSource.Complete();

        await session.StopAsync(CancellationToken.None);

        var events = await ReadEventsAsync(session);

        Assert.Empty(events);
        Assert.True(requestWriter.Completed);
        Assert.Contains(
            browserDebugConsole.Entries,
            entry => entry.Contains("speech-conversation: cid=corr-123", StringComparison.Ordinal)
                && entry.Contains("speech-to-conversation-stream canceled", StringComparison.Ordinal));
    }

    [Fact]
    public async Task StopAsync_WhenCalledTwice_ReturnsWithoutThrowing()
    {
        await using var chunkSource = CreatePcmChunkSource();
        using var call = CreateFinalTranscriptCall();

        await using var session = CreateSession(chunkSource, call);
        chunkSource.PushChunk(new byte[] { 1, 2 });
        chunkSource.Complete();

        await session.StopAsync(CancellationToken.None);
        await session.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task StopAsync_WhenSendLoopWriteIsBlocked_CompletesWithinGraceByCancelling()
    {
        // Die Quelle beendet sich beim Stop regulär; blockiert bleibt gezielt der Schreibaufruf.
        await using var chunkSource = CreatePcmChunkSource();
        var requestWriter = new BlockingClientStreamWriter<AudioChunk>();
        using var call = CreateSpeechCall(requestWriter);

        await using var session = new SpeechToTextStreamingSession(
            chunkSource,
            call,
            Request,
            trace: CreateTrace(),
            stopGrace: TimeSpan.FromMilliseconds(200),
            cancellationToken: CancellationToken.None);

        chunkSource.PushChunk(new byte[] { 1, 2, 3 });
        await requestWriter.FirstWriteStarted.WaitAsync(TimeSpan.FromSeconds(2));

        // Stop muss auch mit blockiertem Schreibaufruf innerhalb des äußeren Testtimeouts abschließen.
        await session.StopAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(2));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-50)]
    public async Task Constructor_WhenStopGraceIsNotPositive_ThrowsArgumentOutOfRange(int graceMilliseconds)
    {
        await using var chunkSource = CreatePcmChunkSource();
        var requestWriter = new CollectingClientStreamWriter<AudioChunk>();
        using var call = CreateSpeechCall(requestWriter);

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => new SpeechToTextStreamingSession(
            chunkSource,
            call,
            Request,
            trace: CreateTrace(),
            stopGrace: TimeSpan.FromMilliseconds(graceMilliseconds),
            cancellationToken: CancellationToken.None));

        Assert.Equal("stopGrace", exception.ParamName);
    }

    [Fact]
    public async Task StopAsync_WhenCalledConcurrently_WaitsForFirstStopToFinish()
    {
        await using var chunkSource = CreatePcmChunkSource(autoCompleteOnStop: false);
        using var call = CreateFinalTranscriptCall();

        await using var session = CreateSession(chunkSource, call);

        var firstStopTask = session.StopAsync(CancellationToken.None);
        await Task.Yield();

        var secondStopTask = session.StopAsync(CancellationToken.None);

        Assert.False(secondStopTask.IsCompleted);

        chunkSource.Complete();

        await Task.WhenAll(firstStopTask, secondStopTask);
    }

    [Fact]
    public async Task StopAsync_WhenDisposedDuringStop_DoesNotFailBecauseSessionWasCancelledConcurrently()
    {
        await using var chunkSource = CreatePcmChunkSource(autoCompleteOnStop: false);
        using var call = CreateFinalTranscriptCall();

        var session = CreateSession(chunkSource, call);

        var stopTask = session.StopAsync(CancellationToken.None);
        await Task.Yield();

        var disposeTask = session.DisposeAsync().AsTask();
        chunkSource.Complete();

        await stopTask;
        await disposeTask;
    }

    [Fact]
    public async Task StopAsync_WhenServerReturnsNoTranscript_CompletesWithoutNoSpeechError()
    {
        await using var chunkSource = CreatePcmChunkSource();
        var requestWriter = new CollectingClientStreamWriter<AudioChunk>();
        using var call = CreateSpeechCall(requestWriter);

        var browserDebugConsole = await InMemoryBrowserDebugConsole.CreateEnabledAsync();

        await using var session = CreateSession(chunkSource, call, browserDebugConsole);
        chunkSource.PushChunk(new byte[] { 1, 2 });
        chunkSource.Complete();

        await session.StopAsync(CancellationToken.None);

        Assert.Contains(
            browserDebugConsole.Entries,
            entry => entry.Contains("speech-conversation: cid=corr-123", StringComparison.Ordinal)
                && entry.Contains("speech-to-conversation-stream completed eventCount=0 transcriptCount=0", StringComparison.Ordinal));
    }

    private static async Task<List<SpeechConversationEvent>> ReadEventsAsync(SpeechToTextStreamingSession session)
    {
        var events = new List<SpeechConversationEvent>();
        await foreach (var conversationEvent in session.Events)
        {
            events.Add(conversationEvent);
        }

        return events;
    }

    private static SpeechToTextStreamingSession CreateSession(
        ControlledSpeechAudioChunkSource chunkSource,
        AsyncDuplexStreamingCall<AudioChunk, GrpcSpeechConversationEvent> call,
        InMemoryBrowserDebugConsole? browserDebugConsole = null)
    {
        return new SpeechToTextStreamingSession(
            chunkSource,
            call,
            Request,
            trace: CreateTrace(browserDebugConsole),
            cancellationToken: CancellationToken.None);
    }

    private static AsyncDuplexStreamingCall<AudioChunk, GrpcSpeechConversationEvent> CreateFinalTranscriptCall()
    {
        return CreateSpeechCall(new CollectingClientStreamWriter<AudioChunk>(), CreateTranscriptFinalized("ok"));
    }
}

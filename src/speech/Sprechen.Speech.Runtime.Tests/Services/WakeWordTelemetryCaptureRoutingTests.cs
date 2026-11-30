using static Sprechen.Speech.Runtime.Tests.Services.WakeWordTelemetryForwardingSinkTestSetup;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(nameof(WakeWordTelemetrySinkTestCollection))]
public sealed class WakeWordTelemetryCaptureRoutingTests
{
    [Fact]
    public async Task CaptureLoop_NoSpeech_WritesExpectedTrace()
    {
        var (sink, trace, _) = CreateSink();

        await sink.RecordCaptureLoopAsync(
            new WakeWordCaptureLoopEvent(CorrelationId, WakeWordCaptureLoopPhase.CaptureNoSpeechRetry, null),
            CancellationToken.None);

        var entry = Assert.Single(trace.Entries);
        Assert.Equal(SpeechAssistantTraceLevel.Information, entry.Level);
        Assert.Equal("Wake-word capture completed without speech and will retry.", entry.Message);
    }

    [Fact]
    public async Task CaptureLoop_CaptureFailed_LogsAndTraces()
    {
        var (sink, trace, logger) = CreateSink();
        var ex = new InvalidOperationException("capfail");

        await sink.RecordCaptureLoopAsync(
            new WakeWordCaptureLoopEvent(CorrelationId, WakeWordCaptureLoopPhase.CaptureFailedRetry, ex),
            CancellationToken.None);

        // Der Fehlergrund soll auch in der Warnung stehen, damit er nicht nur im Debuglog verfügbar ist.
        var traceEntry = Assert.Single(trace.Entries);
        Assert.Equal(SpeechAssistantTraceLevel.Warning, traceEntry.Level);
        Assert.Equal(
            "Wake-word capture failed and the listener will retry. reason=InvalidOperationException: capfail",
            traceEntry.Message);

        var logEntry = Assert.Single(logger.Entries);
        Assert.Equal("Wake word capture failed.", logEntry.Message);
        Assert.Same(ex, logEntry.Exception);
    }

    [Fact]
    public async Task CaptureLoop_CaptureFailedWithoutException_WritesBaseMessageWithoutReason()
    {
        var (sink, trace, _) = CreateSink();

        await sink.RecordCaptureLoopAsync(
            new WakeWordCaptureLoopEvent(CorrelationId, WakeWordCaptureLoopPhase.CaptureFailedRetry, Exception: null),
            CancellationToken.None);

        var traceEntry = Assert.Single(trace.Entries);
        Assert.Equal(SpeechAssistantTraceLevel.Warning, traceEntry.Level);
        Assert.Equal("Wake-word capture failed and the listener will retry.", traceEntry.Message);
    }

    [Fact]
    public async Task CaptureLoop_TranscriptionNoSpeech_WritesExpectedTrace()
    {
        var (sink, trace, _) = CreateSink();

        await sink.RecordCaptureLoopAsync(
            new WakeWordCaptureLoopEvent(CorrelationId, WakeWordCaptureLoopPhase.TranscriptionNoSpeechRetry, null),
            CancellationToken.None);

        var entry = Assert.Single(trace.Entries);
        Assert.Equal("Wake-word transcription returned no speech and the listener will retry.", entry.Message);
    }

    [Theory]
    [InlineData(WakeWordTranscriptionRejectionPhase.QueueFull, "Wake word transcription rejected: queue full.")]
    [InlineData(WakeWordTranscriptionRejectionPhase.BackoffExhausted, "Wake word transcription rejected: backoff exhausted.")]
    [InlineData(WakeWordTranscriptionRejectionPhase.MicGateHardOff, "Wake word transcription rejected: mic gate hard-off.")]
    public async Task TranscriptionRejection_Logged_LogsOnly(WakeWordTranscriptionRejectionPhase phase, string expectedMessage)
    {
        var (sink, trace, logger) = CreateSink();
        var ex = new Exception("rej");

        await sink.RecordTranscriptionRejectionAsync(
            new WakeWordTranscriptionRejectionEvent(CorrelationId, phase, null, ex),
            CancellationToken.None);

        Assert.Empty(trace.Entries);
        var logEntry = Assert.Single(logger.Entries);
        Assert.Equal(expectedMessage, logEntry.Message);
        Assert.Same(ex, logEntry.Exception);
    }

    [Fact]
    public async Task TranscriptionRejection_Dispatched_WritesExpectedTrace()
    {
        var (sink, trace, _) = CreateSink();

        await sink.RecordTranscriptionRejectionAsync(
            new WakeWordTranscriptionRejectionEvent(CorrelationId, WakeWordTranscriptionRejectionPhase.Dispatched, "QUEUE_FULL", null),
            CancellationToken.None);

        var entry = Assert.Single(trace.Entries);
        Assert.Equal(SpeechAssistantTraceLevel.Warning, entry.Level);
        Assert.Equal("Wake-word transcription rejected by worker (code=QUEUE_FULL); re-arming wake listener.", entry.Message);
    }
}

using Microsoft.Extensions.Logging;
using static Sprechen.Speech.Runtime.Tests.Services.WakeWordTelemetryForwardingSinkTestSetup;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(nameof(WakeWordTelemetrySinkTestCollection))]
public sealed class WakeWordTelemetryListenerRoutingTests
{
    [Fact]
    public async Task Listener_Started_WritesExpectedTrace()
    {
        var (sink, trace, logger) = CreateSink();

        await sink.RecordListenerSetupAsync(
            new WakeWordListenerSetupEvent(CorrelationId, WakeWordListenerSetupPhase.Started, "de", null, null, null),
            CancellationToken.None);

        var entry = Assert.Single(trace.Entries);
        Assert.Equal(SpeechAssistantTraceScope.WakeWordEffect, entry.Scope);
        Assert.Equal(SpeechAssistantTraceLevel.Information, entry.Level);
        Assert.Equal("Wake-word listener started for languageCode=de.", entry.Message);
        Assert.Empty(logger.Entries);
    }

    [Fact]
    public async Task Listener_InventoryLoaded_WritesExpectedTrace()
    {
        var (sink, trace, _) = CreateSink();

        await sink.RecordListenerSetupAsync(
            new WakeWordListenerSetupEvent(CorrelationId, WakeWordListenerSetupPhase.InventoryLoaded, null, 3, 1, null),
            CancellationToken.None);

        var entry = Assert.Single(trace.Entries);
        Assert.Equal(SpeechAssistantTraceLevel.Information, entry.Level);
        Assert.Equal("Wake-word inventory loaded. activationFormCount=3 recognitionOnlyActivationFormCount=1", entry.Message);
    }

    [Fact]
    public async Task Listener_Failed_LogsAndTraces()
    {
        var (sink, trace, logger) = CreateSink();
        var ex = new InvalidOperationException("boom");

        await sink.RecordListenerSetupAsync(
            new WakeWordListenerSetupEvent(CorrelationId, WakeWordListenerSetupPhase.Failed, null, null, null, ex),
            CancellationToken.None);

        var traceEntry = Assert.Single(trace.Entries);
        Assert.Equal(SpeechAssistantTraceLevel.Error, traceEntry.Level);
        Assert.Equal("Wake-word listener setup failed.", traceEntry.Message);

        var logEntry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Debug, logEntry.Level);
        Assert.Equal("Wake word listener setup failed.", logEntry.Message);
        Assert.Same(ex, logEntry.Exception);
    }

    [Fact]
    public async Task Acoustic_Detected_WritesExpectedTrace()
    {
        var (sink, trace, _) = CreateSink();

        await sink.RecordAcousticDetectionAsync(
            new WakeWordAcousticDetectionEvent(CorrelationId, WakeWordAcousticDetectionPhase.Detected, "porcupine", null),
            CancellationToken.None);

        var entry = Assert.Single(trace.Entries);
        Assert.Equal("Wake word detected via acoustic detector 'porcupine'.", entry.Message);
    }

    [Theory]
    [InlineData(WakeWordAcousticDetectionPhase.DetectorUnavailable, "Acoustic wake-word detector unavailable. Falling back to lexical activation.")]
    [InlineData(WakeWordAcousticDetectionPhase.DetectorWarmup, "Acoustic wake-word detector still warming up. Falling back to lexical activation.")]
    [InlineData(WakeWordAcousticDetectionPhase.DetectorFailure, "Acoustic wake-word detection failed. Falling back to lexical activation.")]
    public async Task Acoustic_FallbackPhases_LogOnly(WakeWordAcousticDetectionPhase phase, string expectedMessage)
    {
        var (sink, trace, logger) = CreateSink();
        var ex = new Exception("boom");

        await sink.RecordAcousticDetectionAsync(
            new WakeWordAcousticDetectionEvent(CorrelationId, phase, null, ex),
            CancellationToken.None);

        Assert.Empty(trace.Entries);
        var logEntry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Debug, logEntry.Level);
        Assert.Equal(expectedMessage, logEntry.Message);
        Assert.Same(ex, logEntry.Exception);
    }

    [Fact]
    public async Task Fallback_Published_WritesExpectedTrace()
    {
        var (sink, trace, _) = CreateSink();

        await sink.RecordFallbackAsync(
            new WakeWordFallbackEvent(CorrelationId, WakeWordFallbackPhase.Published, "detectorWarmup", null),
            CancellationToken.None);

        var entry = Assert.Single(trace.Entries);
        Assert.Equal("Wake-word listener is using lexical fallback (reasonCode=detectorWarmup).", entry.Message);
    }

    [Fact]
    public async Task Fallback_PublishFailed_LogsOnly()
    {
        var (sink, trace, logger) = CreateSink();
        var ex = new Exception("publish");

        await sink.RecordFallbackAsync(
            new WakeWordFallbackEvent(CorrelationId, WakeWordFallbackPhase.PublishFailed, null, ex),
            CancellationToken.None);

        Assert.Empty(trace.Entries);
        var logEntry = Assert.Single(logger.Entries);
        Assert.Equal("Failed to publish wake-listening fallback state.", logEntry.Message);
        Assert.Same(ex, logEntry.Exception);
    }
}

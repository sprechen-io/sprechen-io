using static Sprechen.Speech.Runtime.Tests.Services.WakeWordTelemetryForwardingSinkTestSetup;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(nameof(WakeWordTelemetrySinkTestCollection))]
public sealed class WakeWordTelemetryActivationRoutingTests
{
    [Theory]
    [InlineData(WakeWordActivationStatus.NoRecognizedSpeech, null, SpeechAssistantTraceLevel.Information, "Wake-word transcription returned no recognized speech.")]
    [InlineData(WakeWordActivationStatus.MissingLeadingWakeWord, 42, SpeechAssistantTraceLevel.Warning, "Wake-word transcription did not match the modeled inventory. confidence=42")]
    [InlineData(WakeWordActivationStatus.MissingLeadingWakeWord, null, SpeechAssistantTraceLevel.Warning, "Wake-word transcription did not match the modeled inventory. confidence=<null>")]
    public async Task Miss_Trace_WritesExpectedTrace(WakeWordActivationStatus status, int? confidence, SpeechAssistantTraceLevel expectedLevel, string expectedMessage)
    {
        var (sink, trace, _) = CreateSink();

        await sink.RecordMissAsync(
            new WakeWordMissEvent(CorrelationId, WakeWordMissPhase.MissTrace, status, confidence, null, null, null, null, null),
            CancellationToken.None);

        var entry = Assert.Single(trace.Entries);
        Assert.Equal(SpeechAssistantTraceScope.WakeWordEffect, entry.Scope);
        Assert.Equal(expectedLevel, entry.Level);
        Assert.Equal(expectedMessage, entry.Message);
    }

    [Fact]
    public async Task Miss_Diagnostic_WritesExpectedTrace()
    {
        var (sink, trace, _) = CreateSink();

        await sink.RecordMissAsync(
            new WakeWordMissEvent(
                CorrelationId,
                WakeWordMissPhase.MissDiagnostic,
                WakeWordActivationStatus.MissingLeadingWakeWord,
                33,
                8,
                4,
                2,
                null,
                new WakeWordMissDiagnosticDetail(
                    TokenCount: 1,
                    ActivationForms: new[] { "Okay" },
                    RecognitionOnlyActivationForms: new[] { "Ok" })),
            CancellationToken.None);

        var entry = Assert.Single(trace.Entries);
        Assert.Equal(SpeechAssistantTraceScope.PostWakeWordRecovery, entry.Scope);
        Assert.Equal("wake miss status=MissingLeadingWakeWord transcriptLen=8 confidence=33 activationFormCount=4 recognitionOnlyActivationFormCount=2 tokenCount=1 activationForms=[Okay] recognitionOnlyActivationForms=[Ok]", entry.Message);
    }

    [Fact]
    public async Task Miss_EarconFailed_LogsAndTraces()
    {
        var (sink, trace, logger) = CreateSink();
        var ex = new Exception("earcon");

        await sink.RecordMissAsync(
            new WakeWordMissEvent(CorrelationId, WakeWordMissPhase.EarconFailed, WakeWordActivationStatus.MissingLeadingWakeWord, null, null, null, null, ex, null),
            CancellationToken.None);

        var traceEntry = Assert.Single(trace.Entries);
        Assert.Equal(SpeechAssistantTraceLevel.Warning, traceEntry.Level);
        Assert.Equal("Wake-word miss earcon playback failed; continuing listener loop.", traceEntry.Message);

        var logEntry = Assert.Single(logger.Entries);
        Assert.Equal("Wake-word miss earcon playback failed.", logEntry.Message);
        Assert.Same(ex, logEntry.Exception);
    }

    [Fact]
    public async Task Miss_RecordingCleanupFailed_LogsAndTraces()
    {
        var (sink, trace, logger) = CreateSink();
        var ex = new Exception("cleanup");

        await sink.RecordMissAsync(
            new WakeWordMissEvent(CorrelationId, WakeWordMissPhase.RecordingCleanupFailed, WakeWordActivationStatus.LeadingWakeWordDetected, null, null, null, null, ex, null),
            CancellationToken.None);

        var traceEntry = Assert.Single(trace.Entries);
        Assert.Equal(SpeechAssistantTraceLevel.Warning, traceEntry.Level);
        Assert.Equal("Wake-word detection could not clear the recording state before transition.", traceEntry.Message);

        var logEntry = Assert.Single(logger.Entries);
        Assert.Equal("Failed to clear recording state before wake word transition.", logEntry.Message);
    }

    [Theory]
    [InlineData(true, "Wake word detected with inline command.")]
    [InlineData(false, "Wake word detected without inline command.")]
    public async Task Activation_LexicalDetected_WritesExpectedTrace(bool commandTextPresent, string expectedMessage)
    {
        var (sink, trace, _) = CreateSink();

        await sink.RecordActivationAsync(
            new WakeWordActivationEvent(CorrelationId, WakeWordActivationPhase.LexicalDetected, commandTextPresent, 0, 0, null),
            CancellationToken.None);

        var entry = Assert.Single(trace.Entries);
        Assert.Equal(SpeechAssistantTraceLevel.Information, entry.Level);
        Assert.Equal(expectedMessage, entry.Message);
    }

    [Fact]
    public async Task Activation_Diagnostic_WritesExpectedTrace()
    {
        var (sink, trace, _) = CreateSink();

        await sink.RecordActivationAsync(
            new WakeWordActivationEvent(CorrelationId, WakeWordActivationPhase.Diagnostic, true, 10, 3, 75),
            CancellationToken.None);

        var entry = Assert.Single(trace.Entries);
        Assert.Equal(SpeechAssistantTraceScope.PostWakeWordRecovery, entry.Scope);
        Assert.Equal("wake activation transcriptLen=10 commandTextLen=3 commandTextPresent=True confidence=75", entry.Message);
    }
}

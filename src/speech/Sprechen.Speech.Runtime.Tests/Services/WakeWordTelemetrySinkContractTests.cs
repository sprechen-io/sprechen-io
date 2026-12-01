using Microsoft.Extensions.Logging.Abstractions;
using static Sprechen.Speech.Runtime.Tests.Services.WakeWordTelemetryForwardingSinkTestSetup;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(nameof(WakeWordTelemetrySinkTestCollection))]
public sealed class WakeWordTelemetrySinkContractTests
{
    [Fact]
    public void Constructor_ThrowsOnNullArgs()
    {
        var trace = new RecordingSpeechAssistantTrace();
        var logger = NullLogger<WakeWordTelemetryForwardingSink>.Instance;

        Assert.Throws<ArgumentNullException>(() => new WakeWordTelemetryForwardingSink(null!, logger));
        Assert.Throws<ArgumentNullException>(() => new WakeWordTelemetryForwardingSink(trace, null!));
    }

    [Fact]
    public void NoOpSink_AllMethodsCompleteSynchronously()
    {
        var sink = NoOpWakeWordTelemetrySink.Instance;

        Assert.True(sink.RecordListenerSetupAsync(new WakeWordListenerSetupEvent(CorrelationId, WakeWordListenerSetupPhase.Started, null, null, null, null), default).IsCompletedSuccessfully);
        Assert.True(sink.RecordAcousticDetectionAsync(new WakeWordAcousticDetectionEvent(CorrelationId, WakeWordAcousticDetectionPhase.Detected, null, null), default).IsCompletedSuccessfully);
        Assert.True(sink.RecordCaptureLoopAsync(new WakeWordCaptureLoopEvent(CorrelationId, WakeWordCaptureLoopPhase.CaptureNoSpeechRetry, null), default).IsCompletedSuccessfully);
        Assert.True(sink.RecordTranscriptionRejectionAsync(new WakeWordTranscriptionRejectionEvent(CorrelationId, WakeWordTranscriptionRejectionPhase.QueueFull, null, null), default).IsCompletedSuccessfully);
        Assert.True(sink.RecordStitchAsync(new WakeWordStitchEvent(CorrelationId, WakeWordStitchPhase.Attached, 0, 0, 0), default).IsCompletedSuccessfully);
        Assert.True(sink.RecordMissAsync(new WakeWordMissEvent(CorrelationId, WakeWordMissPhase.MissTrace, WakeWordActivationStatus.NoRecognizedSpeech, null, null, null, null, null, null), default).IsCompletedSuccessfully);
        Assert.True(sink.RecordActivationAsync(new WakeWordActivationEvent(CorrelationId, WakeWordActivationPhase.LexicalDetected, false, 0, 0, null), default).IsCompletedSuccessfully);
        Assert.True(sink.RecordFallbackAsync(new WakeWordFallbackEvent(CorrelationId, WakeWordFallbackPhase.Published, "x", null), default).IsCompletedSuccessfully);
    }
}

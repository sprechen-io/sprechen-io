using Moq;
using Sprechen.Mda.Contracts.V1.Telemetry;
using Sprechen.VoiceAssistant.Dialogs.Tests.Services;

using EvaluationTelemetryImpl = Sprechen.VoiceAssistant.EvaluationTelemetry.EvaluationTelemetry;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Services.EvaluationTelemetryTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft die Ereignisanzahl über den Aufnahme- und Fehlerbehandlungspfad eines simulierten Feldschritts.
/// Die Auswertung zählt die protokollierten Ereignisse, um doppelte Meldungen derselben Beobachtung zu erkennen.
/// </summary>
public sealed class SilentFieldTurnTelemetryChainTests
{
    [Fact]
    public async Task ASilentFieldTurn_WritesTheNoSpeechLineExactlyOnce()
    {
        var (telemetry, logger) = CreateCapture(new TestStudyTelemetryContext("P123"));
        var captureSpeech = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        CaptureTurnFixture.SetupVoiceCapture(captureSpeech)
            .ThrowsAsync(new NoSpeechDetectedException());

        var session = await StartSessionAsync(telemetry, EvaluationChannel.Voice);
        var (capture, _, _, _, turnContext) = CaptureTurnFixture.Create(captureSpeech.Object, telemetry, session);

        _ = await capture.CaptureAsync(turnContext, InputMode.Voice, CancellationToken.None);

        Assert.Equal(1, CountEvents(logger, TelemetryEventNames.NoSpeechDetected));
        Assert.Equal(0, CountEvents(logger, TelemetryEventNames.SttError));
        Assert.Equal(0, CountEvents(logger, TelemetryEventNames.ValidationErrorOpened));
    }

    [Fact]
    public async Task AnEmptyTranscriptTurn_WritesTheNoSpeechLineExactlyOnce()
    {
        // Auch ein leeres Transkript muss genau eine Meldung über fehlende Sprache erzeugen.
        var (telemetry, logger) = CreateCapture(new TestStudyTelemetryContext("P123"));
        var captureSpeech = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        CaptureTurnFixture.SetupVoiceCapture(captureSpeech)
            .ReturnsAsync(new SpeechCaptureResult(string.Empty, null));

        var session = await StartSessionAsync(telemetry, EvaluationChannel.Voice);
        var (capture, _, _, _, turnContext) = CaptureTurnFixture.Create(captureSpeech.Object, telemetry, session);

        _ = await capture.CaptureAsync(turnContext, InputMode.Voice, CancellationToken.None);

        Assert.Equal(1, CountEvents(logger, TelemetryEventNames.NoSpeechDetected));
        Assert.Equal(0, CountEvents(logger, TelemetryEventNames.SttError));
    }

    [Fact]
    public async Task AnInterruptedCaptureTurn_WritesTheRecognitionLineAndNoSilenceLine()
    {
        // Eine unterbrochene Aufnahme muss als Erkennungsfehler und nicht als Stille gemeldet werden.
        var (telemetry, logger) = CreateCapture(new TestStudyTelemetryContext("P123"));
        var captureSpeech = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        CaptureTurnFixture.SetupVoiceCapture(captureSpeech)
            .ReturnsAsync(new SpeechCaptureResult(null, null, SpeechCaptureFailureCodes.CaptureInterrupted));

        var session = await StartSessionAsync(telemetry, EvaluationChannel.Voice);
        var (capture, _, _, _, turnContext) = CaptureTurnFixture.Create(captureSpeech.Object, telemetry, session);

        _ = await capture.CaptureAsync(turnContext, InputMode.Voice, CancellationToken.None);

        Assert.Equal(1, CountEvents(logger, TelemetryEventNames.SttError));
        Assert.Equal(0, CountEvents(logger, TelemetryEventNames.NoSpeechDetected));
    }

    private static int CountEvents(CapturingLogger<EvaluationTelemetryImpl> logger, string eventName)
        => logger.Entries.Count(entry =>
            entry.Values.TryGetValue("event", out var value)
            && string.Equals(value as string, eventName, StringComparison.Ordinal));
}

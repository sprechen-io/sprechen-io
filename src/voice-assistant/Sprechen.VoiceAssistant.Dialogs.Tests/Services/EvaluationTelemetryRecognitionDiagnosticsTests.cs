using Sprechen.Mda.Contracts.V1.Telemetry;

using static Sprechen.VoiceAssistant.Dialogs.Tests.Services.EvaluationTelemetryTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Services;

[Collection(EvaluationTelemetryTestCollection.Name)]
public sealed class EvaluationTelemetryRecognitionDiagnosticsTests
{
    [Fact]
    public async Task TrackConstraintViolation_RecognitionFault_LogsSttErrorWithTheStudyDiagnosis()
    {
        var (telemetry, session, logger) = await StartCapturedSessionAsync(EvaluationChannel.Voice);

        TrackRecognitionConstraint(telemetry, session, "recognized_as_empty");

        var data = AssertEventData(logger.Entries, expectedCount: 2, eventIndex: 1, "stt_error");
        Assert.Contains("\"error_code\":\"D-STT\"", data, StringComparison.Ordinal);
        Assert.Contains("\"severity\":\"warning\"", data, StringComparison.Ordinal);
        Assert.Contains("\"scope\":\"field\"", data, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TrackConstraintViolation_Silence_LogsTheNoSpeechEventAndNoErrorLine()
    {
        // Fehlende Sprache wird als eigenes Ereignis gemeldet.
        var (telemetry, session, logger) = await StartCapturedSessionAsync(EvaluationChannel.Voice);

        TrackRecognitionConstraint(telemetry, session, "no_speech_detected");

        var data = AssertEventData(logger.Entries, expectedCount: 3, eventIndex: 1, "no_speech_detected");
        Assert.Contains("\"field_id\":\"field-1\"", data, StringComparison.Ordinal);
        // Das zusätzliche Diagnosesignal ist im hier verwendeten Kontext ohne Studienkennung zulässig.
        Assert.Equal("conversational_pacing_signal", logger.Entries[2].Values["event"]);
    }

    [Fact]
    public async Task TrackConstraintViolation_JudgementRestingOnTheTranscript_WritesNoStudyErrorLine()
    {
        var (telemetry, session, logger) = await StartCapturedSessionAsync(EvaluationChannel.Voice);

        TrackRecognitionConstraint(telemetry, session, "unrecognized_input");

        Assert.Single(logger.Entries);
    }

    [Fact]
    public async Task TrackConstraintViolation_LowSttConfidence_LogsSttErrorWithoutClearedPairing()
    {
        var (telemetry, session, logger) = await StartCapturedSessionAsync(EvaluationChannel.Voice);

        // Niedrige Erkennungskonfidenz wird als stt_error gemeldet. Sie eröffnet keinen
        // Validierungsfehler, den die spätere erfolgreiche Eingabe wieder schließen könnte.
        TrackRecognitionConstraint(telemetry, session, "low_stt_confidence");
        telemetry.TrackFieldAttempt(session, "field-1", "voice", success: true);

        AssertEventSequence(logger.Entries, startIndex: 1, "stt_error", "value_change", "conversational_pacing_signal");
        var data = Assert.IsType<string>(logger.Entries[1].Values["data"]);
        Assert.Contains("\"error_code\":\"D-STT\"", data, StringComparison.Ordinal);
        Assert.DoesNotContain(logger.Entries, entry =>
            entry.Values["event"] is string eventName
            && string.Equals(eventName, "validation_error_cleared", StringComparison.Ordinal));
    }

    [Fact]
    public async Task TrackConstraintViolation_RoutedToSttError_CarriesNoTrigger()
    {
        // Das stt_error-Ereignis trägt kein trigger-Feld.
        var (telemetry, session, logger) = await StartCapturedSessionAsync(EvaluationChannel.Voice);

        TrackRecognitionConstraint(telemetry, session, "capture_interrupted");

        var entry = logger.Entries[1];
        Assert.Equal("stt_error", entry.Values["event"]);
        Assert.DoesNotContain("\"trigger\"", (string)entry.Values["data"]!, StringComparison.Ordinal);
    }

    private static void TrackRecognitionConstraint(
        IEvaluationTelemetry telemetry,
        EvaluationSession session,
        string reason)
        => telemetry.TrackConstraintViolation(session, "field-1", reason, "warning", TelemetryErrorTriggers.SystemRecognition);
}

using Sprechen.Mda.Contracts.V1.Telemetry;

using EvaluationTelemetryImpl = Sprechen.VoiceAssistant.EvaluationTelemetry.EvaluationTelemetry;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Services.EvaluationTelemetryTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Services;

[Collection(EvaluationTelemetryTestCollection.Name)]
public sealed class EvaluationTelemetryRecognitionDiagnosticsTests
{
    [Fact]
    public async Task TrackConstraintViolation_RecognitionFault_LogsSttErrorWithTheStudyDiagnosis()
    {
        var logger = new CapturingLogger<EvaluationTelemetryImpl>();
        var telemetry = CreateTelemetry(logger);
        var session = await telemetry.StartSessionAsync("test-app", "form-1", "de", EvaluationChannel.Voice, CancellationToken.None);

        telemetry.TrackConstraintViolation(session, "field-1", "recognized_as_empty", "warning", TelemetryErrorTriggers.SystemRecognition);

        Assert.Equal(2, logger.Entries.Count);
        var entry = logger.Entries[1];
        Assert.Equal("stt_error", entry.Values["event"]);
        var data = Assert.IsType<string>(entry.Values["data"]);
        Assert.Contains("\"error_code\":\"D-STT\"", data, StringComparison.Ordinal);
        Assert.Contains("\"severity\":\"warning\"", data, StringComparison.Ordinal);
        Assert.Contains("\"scope\":\"field\"", data, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TrackConstraintViolation_Silence_LogsTheNoSpeechEventAndNoErrorLine()
    {
        // Fehlende Sprache wird als eigenes Ereignis gemeldet.
        var logger = new CapturingLogger<EvaluationTelemetryImpl>();
        var telemetry = CreateTelemetry(logger);
        var session = await telemetry.StartSessionAsync("test-app", "form-1", "de", EvaluationChannel.Voice, CancellationToken.None);

        telemetry.TrackConstraintViolation(session, "field-1", "no_speech_detected", "warning", TelemetryErrorTriggers.SystemRecognition);

        Assert.Equal(3, logger.Entries.Count);
        Assert.Equal("no_speech_detected", logger.Entries[1].Values["event"]);
        Assert.Contains("\"field_id\":\"field-1\"", (string)logger.Entries[1].Values["data"]!, StringComparison.Ordinal);
        // Das zusätzliche Diagnosesignal ist im hier verwendeten Kontext ohne Studienkennung zulässig.
        Assert.Equal("conversational_pacing_signal", logger.Entries[2].Values["event"]);
    }

    [Fact]
    public async Task TrackConstraintViolation_JudgementRestingOnTheTranscript_WritesNoStudyErrorLine()
    {
        var logger = new CapturingLogger<EvaluationTelemetryImpl>();
        var telemetry = CreateTelemetry(logger);
        var session = await telemetry.StartSessionAsync("test-app", "form-1", "de", EvaluationChannel.Voice, CancellationToken.None);

        telemetry.TrackConstraintViolation(session, "field-1", "unrecognized_input", "warning", TelemetryErrorTriggers.SystemRecognition);

        Assert.Single(logger.Entries);
    }

    [Fact]
    public async Task TrackConstraintViolation_LowSttConfidence_LogsSttErrorWithoutClearedPairing()
    {
        var logger = new CapturingLogger<EvaluationTelemetryImpl>();
        var telemetry = CreateTelemetry(logger);
        var session = await telemetry.StartSessionAsync("test-app", "form-1", "de", EvaluationChannel.Voice, CancellationToken.None);

        // Niedrige Erkennungskonfidenz wird als stt_error gemeldet. Sie eröffnet keinen
        // Validierungsfehler, den die spätere erfolgreiche Eingabe wieder schließen könnte.
        telemetry.TrackConstraintViolation(session, "field-1", "low_stt_confidence", "warning", TelemetryErrorTriggers.SystemRecognition);
        telemetry.TrackFieldAttempt(session, "field-1", "voice", success: true);

        Assert.Equal(4, logger.Entries.Count);
        Assert.Equal("stt_error", logger.Entries[1].Values["event"]);
        var data = Assert.IsType<string>(logger.Entries[1].Values["data"]);
        Assert.Contains("\"error_code\":\"D-STT\"", data, StringComparison.Ordinal);
        Assert.Equal("value_change", logger.Entries[2].Values["event"]);
        Assert.Equal("conversational_pacing_signal", logger.Entries[3].Values["event"]);
        Assert.DoesNotContain(logger.Entries, entry =>
            entry.Values["event"] is string eventName
            && string.Equals(eventName, "validation_error_cleared", StringComparison.Ordinal));
    }

    [Fact]
    public async Task TrackConstraintViolation_RoutedToSttError_CarriesNoTrigger()
    {
        // Das stt_error-Ereignis trägt kein trigger-Feld.
        var logger = new CapturingLogger<EvaluationTelemetryImpl>();
        var telemetry = CreateTelemetry(logger);
        var session = await telemetry.StartSessionAsync("test-app", "form-1", "de", EvaluationChannel.Voice, CancellationToken.None);

        telemetry.TrackConstraintViolation(
            session,
            "field-1",
            "capture_interrupted",
            "warning",
            TelemetryErrorTriggers.SystemRecognition);

        var entry = logger.Entries[1];
        Assert.Equal("stt_error", entry.Values["event"]);
        Assert.DoesNotContain("\"trigger\"", (string)entry.Values["data"]!, StringComparison.Ordinal);
    }
}

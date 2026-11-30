using System.Text.Json;
using Sprechen.Mda.Contracts.V1.Telemetry;

using EvaluationTelemetryImpl = Sprechen.VoiceAssistant.EvaluationTelemetry.EvaluationTelemetry;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Services.EvaluationTelemetryTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Services;

[Collection(EvaluationTelemetryTestCollection.Name)]
public sealed class EvaluationTelemetrySpeechCaptureTests
{
    [Fact]
    public async Task TrackNoSpeechDetected_LogsNoSpeechDetectedEvent()
    {
        var logger = new CapturingLogger<EvaluationTelemetryImpl>();
        var telemetry = CreateTelemetry(logger);
        var session = await telemetry.StartSessionAsync("test-app", "form-1", "de", EvaluationChannel.Voice, CancellationToken.None);

        telemetry.TrackNoSpeechDetected(session, "field-1");

        Assert.Equal(3, logger.Entries.Count);
        var entry = logger.Entries[1];
        Assert.Equal("no_speech_detected", entry.Values["event"]);
        var data = Assert.IsType<string>(entry.Values["data"]);
        using var document = JsonDocument.Parse(data);
        AssertJsonObjectPropertyNames(document.RootElement, "field_id");
        Assert.Equal("field-1", document.RootElement.GetProperty("field_id").GetString());

        var pacingEntry = logger.Entries[2];
        Assert.Equal("conversational_pacing_signal", pacingEntry.Values["event"]);
        var pacingData = Assert.IsType<string>(pacingEntry.Values["data"]);
        using var pacingDocument = JsonDocument.Parse(pacingData);
        AssertJsonObjectPropertyNames(pacingDocument.RootElement, "signal_type", "field_id");
        Assert.Equal("no_input", pacingDocument.RootElement.GetProperty("signal_type").GetString());
    }

    [Fact]
    public void TrackNoSpeechDetected_WithoutAFormSession_OmitsFieldIdAndCarriesCondition()
    {
        var logger = new CapturingLogger<EvaluationTelemetryImpl>();
        var telemetry = CreateTelemetry(logger);

        telemetry.TrackNoSpeechDetected();

        var entry = Assert.Single(logger.Entries);
        Assert.Equal("no_speech_detected", entry.Values["event"]);
        Assert.Equal("B", entry.Values["condition"]);
        Assert.Equal(TelemetryEnvelopeContextDefaults.UnknownParticipantId, entry.Values["participant_id"]);
        Assert.Equal(TelemetryEnvelopeContextDefaults.UnknownTaskId, entry.Values["task_id"]);
        var data = Assert.IsType<string>(entry.Values["data"]);
        using var document = JsonDocument.Parse(data);
        Assert.False(document.RootElement.TryGetProperty("field_id", out _));
    }

    [Fact]
    public void TrackNoSpeechDetected_WithoutAFormSession_WhenStudyContextIsPresent_CarriesParticipantAndTask()
    {
        var logger = new CapturingLogger<EvaluationTelemetryImpl>();
        var studyContext = new StudyTelemetryContext();
        studyContext.SetStudyContext("p942demo");
        var telemetry = CreateTelemetry(logger, studyContext);

        telemetry.TrackNoSpeechDetected();

        var entry = Assert.Single(logger.Entries);
        Assert.Equal("p942demo", entry.Values["participant_id"]);
        Assert.Equal("B", entry.Values["condition"]);
        Assert.Equal(TelemetryEnvelopeContextDefaults.UnknownTaskId, entry.Values["task_id"]);
        Assert.Equal(TelemetryEnvelopeContextDefaults.UnknownApplicationId, entry.Values["application_id"]);
    }

    [Fact]
    public void TrackNoSpeechDetected_WhenAParticipantTokenIsBound_KeepsTheTokenAndUsesPlaceholderTask()
    {
        var logger = new CapturingLogger<EvaluationTelemetryImpl>();
        var studyContext = new StudyTelemetryContext();
        studyContext.SetStudyContext("x9jdln");
        var telemetry = CreateTelemetry(logger, studyContext);

        telemetry.TrackNoSpeechDetected();

        var entry = Assert.Single(logger.Entries);
        Assert.Equal("no_speech_detected", entry.Values["event"]);
        Assert.Equal("x9jdln", entry.Values["participant_id"]);
        Assert.Equal("B", entry.Values["condition"]);
        Assert.Equal(TelemetryEnvelopeContextDefaults.UnknownTaskId, entry.Values["task_id"]);
        Assert.Equal(TelemetryRecordProvenances.Participant, entry.Values["record_provenance"]);
        var data = Assert.IsType<string>(entry.Values["data"]);
        using var document = JsonDocument.Parse(data);
        Assert.False(document.RootElement.TryGetProperty("field_id", out _));
    }

    [Fact]
    public async Task ConversationalPacingSignal_AfterListeningWindow_IncludesAttemptButNoSyntheticResponseLatency()
    {
        var logger = new CapturingLogger<EvaluationTelemetryImpl>();
        var telemetry = CreateTelemetry(logger);
        var session = await telemetry.StartSessionAsync("test-app", "form-1", "de", EvaluationChannel.Voice, CancellationToken.None);

        telemetry.TrackStateEntry(session, "LISTENING");
        telemetry.TrackFieldAttempt(session, "field-1", "voice", success: true, sttConfidencePercent: 77);

        Assert.Equal(3, logger.Entries.Count);
        Assert.Equal("value_change", logger.Entries[1].Values["event"]);
        Assert.Equal("conversational_pacing_signal", logger.Entries[2].Values["event"]);

        var data = Assert.IsType<string>(logger.Entries[2].Values["data"]);
        using var document = JsonDocument.Parse(data);
        AssertJsonObjectPropertyNames(
            document.RootElement,
            "signal_type",
            "field_id",
            "input_mode",
            "success",
            "attempt_number",
            "stt_confidence");
        Assert.Equal("field_attempt", document.RootElement.GetProperty("signal_type").GetString());
        Assert.Equal(1, document.RootElement.GetProperty("attempt_number").GetInt32());
        Assert.False(document.RootElement.TryGetProperty("response_latency_ms", out _));
    }

    [Fact]
    public async Task ConversationalPacingSignal_WhenListeningWindowRetries_LogsCaptureRetry()
    {
        var logger = new CapturingLogger<EvaluationTelemetryImpl>();
        var telemetry = CreateTelemetry(logger);
        var session = await telemetry.StartSessionAsync("test-app", "form-1", "de", EvaluationChannel.Voice, CancellationToken.None);

        telemetry.TrackStateEntry(session, "LISTENING");
        telemetry.TrackNoSpeechDetected(session, "field-1");
        telemetry.TrackStateEntry(session, "LISTENING");

        Assert.Equal(4, logger.Entries.Count);
        Assert.Equal("conversational_pacing_signal", logger.Entries[2].Values["event"]);
        var noInputData = Assert.IsType<string>(logger.Entries[2].Values["data"]);
        using var noInputDocument = JsonDocument.Parse(noInputData);
        Assert.Equal("no_input", noInputDocument.RootElement.GetProperty("signal_type").GetString());
        Assert.Equal(1, noInputDocument.RootElement.GetProperty("attempt_number").GetInt32());
        Assert.False(noInputDocument.RootElement.TryGetProperty("response_latency_ms", out _));

        Assert.Equal("conversational_pacing_signal", logger.Entries[3].Values["event"]);
        var retryData = Assert.IsType<string>(logger.Entries[3].Values["data"]);
        using var retryDocument = JsonDocument.Parse(retryData);
        AssertJsonObjectPropertyNames(retryDocument.RootElement, "signal_type", "attempt_number");
        Assert.Equal("capture_retry", retryDocument.RootElement.GetProperty("signal_type").GetString());
        Assert.Equal(2, retryDocument.RootElement.GetProperty("attempt_number").GetInt32());
    }

    [Fact]
    public async Task TrackBargeIn_UsesLastFocusedField()
    {
        var logger = new CapturingLogger<EvaluationTelemetryImpl>();
        var telemetry = CreateTelemetry(logger);
        var session = await telemetry.StartSessionAsync("test-app", "form-1", "de", EvaluationChannel.Voice, CancellationToken.None);
        telemetry.TrackFieldFocus(session, "field-1");

        telemetry.TrackBargeIn(session, "dialog.help");

        Assert.Equal(4, logger.Entries.Count);
        var entry = logger.Entries[2];
        Assert.Equal("barge_in", entry.Values["event"]);
        var data = Assert.IsType<string>(entry.Values["data"]);
        Assert.Contains("\"field_id\":\"field-1\"", data, StringComparison.Ordinal);
        Assert.Contains("\"interrupted_prompt_id\":\"dialog.help\"", data, StringComparison.Ordinal);

        var pacingEntry = logger.Entries[3];
        Assert.Equal("conversational_pacing_signal", pacingEntry.Values["event"]);
        var pacingData = Assert.IsType<string>(pacingEntry.Values["data"]);
        using var pacingDocument = JsonDocument.Parse(pacingData);
        AssertJsonObjectPropertyNames(pacingDocument.RootElement, "signal_type", "field_id", "interrupted_prompt_id");
        Assert.Equal("barge_in", pacingDocument.RootElement.GetProperty("signal_type").GetString());
    }
}

using System.Text.Json;
using Sprechen.Mda.Contracts.V1.Telemetry;

using static Sprechen.VoiceAssistant.Dialogs.Tests.Services.EvaluationTelemetryTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Services;

[Collection(EvaluationTelemetryTestCollection.Name)]
public sealed class EvaluationTelemetrySpeechCaptureTests
{
    [Fact]
    public async Task TrackNoSpeechDetected_LogsNoSpeechDetectedEvent()
    {
        var (telemetry, session, logger) = await StartCapturedSessionAsync(EvaluationChannel.Voice);

        telemetry.TrackNoSpeechDetected(session, "field-1");

        Assert.Equal(3, logger.Entries.Count);
        using var document = ParseEventData(logger.Entries[1], "no_speech_detected");
        AssertJsonObjectPropertyNames(document.RootElement, "field_id");
        Assert.Equal("field-1", document.RootElement.GetProperty("field_id").GetString());

        using var pacingDocument = ParseEventData(logger.Entries[2], "conversational_pacing_signal");
        AssertJsonObjectPropertyNames(pacingDocument.RootElement, "signal_type", "field_id");
        Assert.Equal("no_input", pacingDocument.RootElement.GetProperty("signal_type").GetString());
    }

    [Fact]
    public void TrackNoSpeechDetected_WithoutAFormSession_OmitsFieldIdAndCarriesCondition()
    {
        var (telemetry, logger) = CreateCapture();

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
        var studyContext = new StudyTelemetryContext();
        studyContext.SetStudyContext("p942demo");
        var (telemetry, logger) = CreateCapture(studyContext);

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
        var studyContext = new StudyTelemetryContext();
        studyContext.SetStudyContext("x9jdln");
        var (telemetry, logger) = CreateCapture(studyContext);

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
        var (telemetry, session, logger) = await StartCapturedSessionAsync(EvaluationChannel.Voice);

        telemetry.TrackStateEntry(session, "LISTENING");
        telemetry.TrackFieldAttempt(session, "field-1", "voice", success: true, sttConfidencePercent: 77);

        Assert.Equal(3, logger.Entries.Count);
        Assert.Equal("value_change", logger.Entries[1].Values["event"]);
        using var document = ParseEventData(logger.Entries[2], "conversational_pacing_signal");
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
        var (telemetry, session, logger) = await StartCapturedSessionAsync(EvaluationChannel.Voice);

        telemetry.TrackStateEntry(session, "LISTENING");
        telemetry.TrackNoSpeechDetected(session, "field-1");
        telemetry.TrackStateEntry(session, "LISTENING");

        Assert.Equal(4, logger.Entries.Count);
        using var noInputDocument = ParseEventData(logger.Entries[2], "conversational_pacing_signal");
        Assert.Equal("no_input", noInputDocument.RootElement.GetProperty("signal_type").GetString());
        Assert.Equal(1, noInputDocument.RootElement.GetProperty("attempt_number").GetInt32());
        Assert.False(noInputDocument.RootElement.TryGetProperty("response_latency_ms", out _));

        using var retryDocument = ParseEventData(logger.Entries[3], "conversational_pacing_signal");
        AssertJsonObjectPropertyNames(retryDocument.RootElement, "signal_type", "attempt_number");
        Assert.Equal("capture_retry", retryDocument.RootElement.GetProperty("signal_type").GetString());
        Assert.Equal(2, retryDocument.RootElement.GetProperty("attempt_number").GetInt32());
    }

    [Fact]
    public async Task TrackBargeIn_UsesLastFocusedField()
    {
        var (telemetry, session, logger) = await StartCapturedSessionAsync(EvaluationChannel.Voice);
        telemetry.TrackFieldFocus(session, "field-1");

        telemetry.TrackBargeIn(session, "dialog.help");

        Assert.Equal(4, logger.Entries.Count);
        var data = AssertEventData(logger.Entries[2], "barge_in");
        Assert.Contains("\"field_id\":\"field-1\"", data, StringComparison.Ordinal);
        Assert.Contains("\"interrupted_prompt_id\":\"dialog.help\"", data, StringComparison.Ordinal);

        using var pacingDocument = ParseEventData(logger.Entries[3], "conversational_pacing_signal");
        AssertJsonObjectPropertyNames(pacingDocument.RootElement, "signal_type", "field_id", "interrupted_prompt_id");
        Assert.Equal("barge_in", pacingDocument.RootElement.GetProperty("signal_type").GetString());
    }
}

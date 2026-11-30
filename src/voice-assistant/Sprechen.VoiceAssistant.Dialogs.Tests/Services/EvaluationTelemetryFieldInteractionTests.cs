using System.Text.Json;
using Sprechen.Mda.Contracts.V1.Telemetry;

using EvaluationTelemetryImpl = Sprechen.VoiceAssistant.EvaluationTelemetry.EvaluationTelemetry;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Services.EvaluationTelemetryTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Services;

[Collection(EvaluationTelemetryTestCollection.Name)]
public sealed class EvaluationTelemetryFieldInteractionTests
{
    [Fact]
    public async Task TrackFieldFocus_LogsFocusChangeEnvelope()
    {
        var logger = new CapturingLogger<EvaluationTelemetryImpl>();
        var telemetry = CreateTelemetry(logger);
        var session = await telemetry.StartSessionAsync("test-app", "form-1", "de", EvaluationChannel.Html, CancellationToken.None);

        telemetry.TrackFieldFocus(session, "field-1");

        Assert.Equal(2, logger.Entries.Count);
        var entry = logger.Entries[1];
        Assert.Equal("focus_change", entry.Values["event"]);
        Assert.Equal("A", entry.Values["condition"]);
        // Die erste Zustandsübernahme verwendet die bereits laufende Version.
        Assert.Equal(1, entry.Values["state_version"]);
        var data = Assert.IsType<string>(entry.Values["data"]);
        using var document = JsonDocument.Parse(data);
        AssertJsonObjectPropertyNames(document.RootElement, "field_id");
        Assert.Equal("field-1", document.RootElement.GetProperty("field_id").GetString());
    }

    [Fact]
    public async Task TrackFieldFocus_WhenFieldDoesNotChange_DoesNotEmitDuplicateFocusChange()
    {
        var logger = new CapturingLogger<EvaluationTelemetryImpl>();
        var telemetry = CreateTelemetry(logger);
        var session = await telemetry.StartSessionAsync("test-app", "form-1", "de", EvaluationChannel.Html, CancellationToken.None);

        telemetry.TrackFieldFocus(session, "field-1");
        telemetry.TrackFieldFocus(session, "field-1");
        telemetry.TrackFieldFocus(session, "field-2");

        Assert.Equal(3, logger.Entries.Count);
        Assert.Equal("task_start", logger.Entries[0].Values["event"]);
        Assert.Equal("focus_change", logger.Entries[1].Values["event"]);
        Assert.Equal("focus_change", logger.Entries[2].Values["event"]);
        // Der Wechsel zu field-2 erhöht die Version einmal; die wiederholte Meldung für field-1 nicht.
        Assert.Equal(2, logger.Entries[2].Values["state_version"]);
    }

    [Fact]
    public async Task TrackFieldAttempt_LogsValueChangeEnvelope()
    {
        var logger = new CapturingLogger<EvaluationTelemetryImpl>();
        var telemetry = CreateTelemetry(logger);
        var session = await telemetry.StartSessionAsync("test-app", "task-form", "de", EvaluationChannel.Voice, CancellationToken.None);

        telemetry.TrackFieldAttempt(session, "field-1", "voice", success: true, sttConfidencePercent: 85);

        Assert.Equal(3, logger.Entries.Count);
        var entry = logger.Entries[1];
        Assert.Equal("value_change", entry.Values["event"]);
        Assert.Equal("B", entry.Values["condition"]);
        Assert.Equal(TelemetryEnvelopeContextDefaults.UnknownParticipantId, entry.Values["participant_id"]);
        Assert.Equal("task-form", entry.Values["task_id"]);
        Assert.Equal(TelemetryRecordProvenances.Demonstration, entry.Values["record_provenance"]);
        var data = Assert.IsType<string>(entry.Values["data"]);
        using var document = JsonDocument.Parse(data);
        AssertJsonObjectPropertyNames(document.RootElement, "field_id", "stt_confidence");
        Assert.Equal("field-1", document.RootElement.GetProperty("field_id").GetString());
        Assert.Equal(85, document.RootElement.GetProperty("stt_confidence").GetInt32());

        var pacingEntry = logger.Entries[2];
        Assert.Equal("conversational_pacing_signal", pacingEntry.Values["event"]);
        var pacingData = Assert.IsType<string>(pacingEntry.Values["data"]);
        using var pacingDocument = JsonDocument.Parse(pacingData);
        AssertJsonObjectPropertyNames(
            pacingDocument.RootElement,
            "signal_type",
            "field_id",
            "input_mode",
            "success",
            "stt_confidence");
        Assert.Equal("field_attempt", pacingDocument.RootElement.GetProperty("signal_type").GetString());
        Assert.Equal("voice", pacingDocument.RootElement.GetProperty("input_mode").GetString());
        Assert.True(pacingDocument.RootElement.GetProperty("success").GetBoolean());
        Assert.Equal(85, pacingDocument.RootElement.GetProperty("stt_confidence").GetInt32());
    }

    [Fact]
    public async Task TrackFieldAttempt_WhenNotSuccessful_LogsPacingSignalButNoValueChange()
    {
        var logger = new CapturingLogger<EvaluationTelemetryImpl>();
        var telemetry = CreateTelemetry(logger);
        var session = await telemetry.StartSessionAsync("test-app", "task-form", "de", EvaluationChannel.Voice, CancellationToken.None);

        telemetry.TrackFieldAttempt(session, "field-1", "voice", success: false, sttConfidencePercent: 20);

        Assert.Equal(2, logger.Entries.Count);
        Assert.Equal("task_start", logger.Entries[0].Values["event"]);
        Assert.Equal("conversational_pacing_signal", logger.Entries[1].Values["event"]);
        var data = Assert.IsType<string>(logger.Entries[1].Values["data"]);
        using var document = JsonDocument.Parse(data);
        AssertJsonObjectPropertyNames(
            document.RootElement,
            "signal_type",
            "field_id",
            "input_mode",
            "success",
            "stt_confidence");
        Assert.Equal("field_attempt", document.RootElement.GetProperty("signal_type").GetString());
        Assert.False(document.RootElement.GetProperty("success").GetBoolean());
        Assert.Equal(20, document.RootElement.GetProperty("stt_confidence").GetInt32());
    }

    [Fact]
    public async Task TrackRepairAttempt_LogsSystemFeedback()
    {
        var logger = new CapturingLogger<EvaluationTelemetryImpl>();
        var telemetry = CreateTelemetry(logger);
        var session = await telemetry.StartSessionAsync("test-app", "form-1", "de", EvaluationChannel.Voice, CancellationToken.None);

        telemetry.TrackRepairAttempt(session, "field-1", "charEdit");

        Assert.Equal(3, logger.Entries.Count);
        var entry = logger.Entries[1];
        Assert.Equal("system_feedback", entry.Values["event"]);
        var data = Assert.IsType<string>(entry.Values["data"]);
        Assert.Contains("\"type\":\"help\"", data, StringComparison.Ordinal);

        var pacingEntry = logger.Entries[2];
        Assert.Equal("conversational_pacing_signal", pacingEntry.Values["event"]);
        var pacingData = Assert.IsType<string>(pacingEntry.Values["data"]);
        using var pacingDocument = JsonDocument.Parse(pacingData);
        AssertJsonObjectPropertyNames(pacingDocument.RootElement, "signal_type", "field_id", "repair_mode");
        Assert.Equal("repair_attempt", pacingDocument.RootElement.GetProperty("signal_type").GetString());
        Assert.Equal("charEdit", pacingDocument.RootElement.GetProperty("repair_mode").GetString());
    }

    [Fact]
    public async Task TrackInputModeChanged_LogsInputModeChangedEvent()
    {
        var logger = new CapturingLogger<EvaluationTelemetryImpl>();
        var telemetry = CreateTelemetry(logger);
        var session = await telemetry.StartSessionAsync("test-app", "form-1", "de", EvaluationChannel.Voice, CancellationToken.None);

        telemetry.TrackInputModeChanged(
            session,
            "field-1",
            InputModes.Voice,
            InputModes.Keyboard,
            TelemetryInputModeTriggers.ExplicitCommand);

        Assert.Equal(2, logger.Entries.Count);
        var entry = logger.Entries[1];
        Assert.Equal("input_mode_changed", entry.Values["event"]);
        var data = Assert.IsType<string>(entry.Values["data"]);
        Assert.Contains("\"field_id\":\"field-1\"", data, StringComparison.Ordinal);
        Assert.Contains("\"from_mode\":\"voice\"", data, StringComparison.Ordinal);
        Assert.Contains("\"to_mode\":\"keyboard\"", data, StringComparison.Ordinal);
        Assert.Contains("\"trigger\":\"explicit_command\"", data, StringComparison.Ordinal);
    }
}

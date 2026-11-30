using System.Text.Json;
using Sprechen.EvaluationTelemetry.Ingestion;
using Sprechen.Mda.Contracts.V1.Telemetry;

namespace Sprechen.Forms.Tests.Services;

internal static class EvaluationTelemetryEventPayloadFixture
{
    private const string ReceiptTime = "2026-09-10T12:34:56.1234567+02:00";

    private static readonly IReadOnlyDictionary<string, string> ValidEventData =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "task_start", """{"canonical_transitions":[]}""" },
            { "task_end", """{"end_state":"process_submitted","canonical_transitions":[],"mismatch_code":"none","correctness_basis":"log_and_system_check"}""" },
            { "navigation_changed", """{"current_field_id":"f1","current_field_group_id":"g1","navigation_index":1,"navigation_total":5,"canonical_transitions":[{"canonical_class":"field_target_changed","scope":"field","object_id":"f1","resulting_state":"targeted"},{"canonical_class":"field_group_target_changed","scope":"field_group","object_id":"g1","resulting_state":"targeted"}]}""" },
            { "field_relevance_changed", """{"field_id":"f1","field_group_id":"g1","relevant":true,"canonical_transitions":[]}""" },
            { "field_completion_changed", """{"field_id":"f1","field_group_id":"g1","relevant":true,"required":true,"completed":true,"canonical_transitions":[{"canonical_class":"field_completion_changed","scope":"field","object_id":"f1","resulting_state":"complete"}]}""" },
            { "field_group_relevance_changed", """{"field_group_id":"g1","relevant":true,"canonical_transitions":[]}""" },
            { "field_group_completion_changed", """{"field_group_id":"g1","relevant":true,"completed":false,"canonical_transitions":[{"canonical_class":"field_group_completion_changed","scope":"field_group","object_id":"g1","resulting_state":"incomplete"}]}""" },
            { "status_snapshot", """{"navigation":{"current_field_id":"f1","current_field_group_id":"g1","navigation_index":1,"navigation_total":5},"progress":{"allFields":{"completed":1,"total":2},"requiredFieldsOnly":{"completed":1,"total":1},"fieldGroupBased":{"completed":0,"total":1}},"canonical_transitions":[]}""" },
            { "validation_error_opened", """{"error_code":"D-VALIDATION","severity":"error","scope":"field","trigger":"user_input","canonical_transitions":[]}""" },
            { "validation_error_cleared", """{"error_code":"D-VALIDATION","severity":"info","scope":"field","canonical_transitions":[]}""" },
            { "navigation_error", """{"error_code":"D-NAVIGATION","severity":"error","scope":"cross_group","canonical_transitions":[]}""" },
            { "stt_error", """{"error_code":"D-STT","severity":"warning","scope":"field","canonical_transitions":[]}""" },
            { "intent_recognized", """{"intent":"NAVIGATE","canonical_transitions":[]}""" },
            { "system_feedback", """{"type":"status","canonical_transitions":[]}""" },
            { "focus_change", """{"field_id":"f1","canonical_transitions":[{"canonical_class":"field_target_changed","scope":"field","object_id":"f1","resulting_state":"targeted"}]}""" },
            { "value_change", """{"field_id":"f1","canonical_transitions":[{"canonical_class":"confirmed_field_value_changed","scope":"field","object_id":"f1","resulting_state":"confirmed_changed"}]}""" },
            { "manual_step", """{"note":"manual observation","canonical_transitions":[{"canonical_class":"field_target_changed","scope":"field","object_id":"f1","resulting_state":"targeted"}]}""" },
            { "ambiguity_resolved", """{"ambiguity_type":"input_vs_command","resolution_strategy":"context_default","signal_class":"ambiguous","result":"accepted","field_id":"f1","command_id":"next","canonical_transitions":[]}""" },
            { "input_mode_changed", """{"from_mode":"voice","to_mode":"keyboard","field_id":"f1","trigger":"automatic","canonical_transitions":[]}""" },
            { "destructive_command_resolved", """{"command_id":"cancel","confirmed":true,"canonical_transitions":[]}""" },
            { "barge_in", """{"field_id":"f1","interrupted_prompt_id":"dialog.help","canonical_transitions":[]}""" },
            { "wake_word_listener_setup", """{"phase":"Started","event_code":"WAKE_WORD_LISTENER_STARTED","language_code":"de-DE","canonical_transitions":[]}""" },
            { "wake_word_acoustic_detection", """{"phase":"Detected","event_code":"WAKE_WORD_ACOUSTIC_DETECTED","detector_id":"local","canonical_transitions":[]}""" },
            { "wake_word_capture_loop", """{"phase":"CaptureNoSpeechRetry","event_code":"WAKE_WORD_CAPTURE_NO_SPEECH_RETRY","canonical_transitions":[]}""" },
            { "wake_word_transcription_rejection", """{"phase":"QueueFull","event_code":"WAKE_WORD_TRANSCRIPTION_QUEUE_FULL","failure_code":"QUEUE_FULL","canonical_transitions":[]}""" },
            { "wake_stitch", """{"phase":"Attached","event_code":"WAKE_STITCH_ATTACHED","transcript_text_length":4,"stitched_transcript_length":12,"command_text_length":8,"canonical_transitions":[]}""" },
            { "wake_word_miss", """{"phase":"MissTrace","event_code":"WAKE_WORD_MISS_TRACE","status":"MissingLeadingWakeWord","canonical_transitions":[]}""" },
            { "wake_word_activation", """{"phase":"LexicalDetected","event_code":"WAKE_WORD_ACTIVATION_LEXICAL_DETECTED","command_text_present":true,"canonical_transitions":[]}""" },
            { "wake_word_fallback", """{"phase":"Published","event_code":"WAKE_WORD_FALLBACK_PUBLISHED","reason_code":"FORCED","canonical_transitions":[]}""" },
        };

    internal static TelemetryEventPayload CreateValidPayload() => CreatePayloadForEvent("task_start");

    internal static TelemetryEventPayload CreatePayloadForEvent(string eventName)
    {
        if (eventName is null || !ValidEventData.TryGetValue(eventName, out var data))
        {
            throw new ArgumentOutOfRangeException(nameof(eventName), eventName, "Unsupported event for test.");
        }

        return CreatePayloadWithData(eventName, data);
    }

    internal static TelemetryEventPayload CreatePayloadWithData(string eventName, string? dataJson) =>
        CreateTrialPayload() with
        {
            Event = eventName,
            ClientOffsetMs = 0,
            RecordReceivedAt = ReceiptTime,
            Data = dataJson is null ? null : ParseJson(dataJson),
        };

    internal static TelemetryEventPayload CreateTrialPayload() =>
        new()
        {
            EventId = "0123456789abcdef0123456789abcdef",
            SessionId = "abcdef0123456789abcdef0123456789",
            ParticipantId = "P001",
            Condition = "A",
            ApplicationId = "sample.checkout",
            TaskId = "T01",
            RecordProvenance = TelemetryRecordProvenances.Participant,
            Event = "task_start",
            StateVersion = 0,
        };

    internal static JsonElement ParseJson(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }
}

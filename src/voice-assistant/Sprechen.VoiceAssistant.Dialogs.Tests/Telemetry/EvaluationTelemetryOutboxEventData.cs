using Sprechen.Mda.Contracts.V1.Telemetry;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry;

internal static class EvaluationTelemetryOutboxEventData
{
    internal static void EnqueueFocusChange(
        EvaluationTelemetryTaskOutbox outbox,
        EvaluationSession session,
        EvaluationTelemetryEnvelopeIdentity identity)
    {
        var attachment = EvaluationTelemetryTransitionAttacher.Attach(
            TelemetryEventNames.FocusChange,
            new Dictionary<string, object?>
            {
                [TelemetryPayloadProperties.FieldId] = "field-1",
            });
        outbox.EnqueueTaskEvent(
            session, identity, TelemetryEventNames.FocusChange, attachment.Payload, attachment.Transitions);
    }

    internal static TelemetryCanonicalTransition[] CreateIncompleteCompletionBaseline(string fieldId)
        =>
        [
            Assert.Single(TelemetryCanonicalTransitionProjection.ForFieldCompletionChanged(fieldId, completed: false)),
            Assert.Single(TelemetryCanonicalTransitionProjection.ForFieldGroupCompletionChanged("group-1", completed: false)),
        ];

    internal static EvaluationTelemetryTaskEventInput CreateFieldCompletionInput(string fieldId, bool completed)
    {
        var attachment = EvaluationTelemetryTransitionAttacher.Attach(
            TelemetryEventNames.FieldCompletionChanged,
            new Dictionary<string, object?>
            {
                [TelemetryPayloadProperties.FieldId] = fieldId,
                [TelemetryPayloadProperties.FieldGroupId] = "group-1",
                [TelemetryPayloadProperties.Relevant] = true,
                [TelemetryPayloadProperties.Required] = true,
                [TelemetryPayloadProperties.Completed] = completed,
            });
        return new EvaluationTelemetryTaskEventInput(
            TelemetryEventNames.FieldCompletionChanged,
            attachment.Payload,
            attachment.Transitions);
    }
}

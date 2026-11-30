using System.Text.Json;
using Microsoft.Extensions.Logging;
using Sprechen.Mda.Contracts.V1.Preflight;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandDialogTelemetryFixture
{
    internal static IEvaluationTelemetry CreateTelemetry(ILogger<EvaluationTelemetry> logger)
    {
        ArgumentNullException.ThrowIfNull(logger);

        var context = new StudyTelemetryContext();
        var listeningAttempts = new EvaluationTelemetryListeningAttempts();
        var sessionStateStore = new EvaluationTelemetrySessionStateStore(listeningAttempts);
        var payloads = new EvaluationSessionTelemetryPayloads();
        var validator = new EvaluationTelemetryCheckpointValidator(
            payloads,
            new EvaluationTelemetryCheckpointEventValidator(
                new TelemetryEnvelopeSchemaValidator()), new Sprechen.VoiceAssistant.EvaluationTelemetry.OperationalProbeSession());
        var outbox = new EvaluationTelemetryTaskOutbox(
            context,
            new EvaluationTelemetryOutboxInfrastructure(
                new InMemoryEvaluationTelemetryOutboxStore(),
                new RecordingEvaluationTelemetryDeliveryTransport(),
                new ImmediateEvaluationTelemetryExclusiveLease(),
                new EvaluationTelemetryRetryDelay(),
                Options.Create(new EvaluationTelemetryOptions { RequireStudyContext = false }),
                logger),
            new EvaluationTelemetryStoredEventFactory(
                new EvaluationTelemetryEnvelopeSerializer(new TelemetryEnvelopeSchemaValidator()),
                payloads),
            validator, new Sprechen.VoiceAssistant.EvaluationTelemetry.OperationalProbeSession());
        var envelopeEmitter = new EvaluationTelemetryEnvelopeEmitter(
            context,
            outbox, new Sprechen.VoiceAssistant.EvaluationTelemetry.OperationalProbeSession());
        var sessionPayloads = new EvaluationSessionTelemetryPayloads();
        var fieldPayloads = new EvaluationFieldTelemetryPayloads();
        var statusPayloads = new EvaluationStatusTelemetryPayloads();
        var commandPayloads = new EvaluationCommandTelemetryPayloads();
        var pacingPayloads = new EvaluationConversationalPacingTelemetryPayloads();
        var pacingTelemetry = new EvaluationConversationalPacingTelemetry(
            listeningAttempts,
            envelopeEmitter,
            pacingPayloads,
            context);
        var detailedStatusChangeDetector = new EvaluationTelemetryDetailedStatusChangeDetector(statusPayloads);

        return new EvaluationTelemetry(
            new EvaluationSessionTelemetry(
                context,
                sessionStateStore,
                envelopeEmitter,
                sessionPayloads,
                pacingTelemetry),
            new EvaluationFormTelemetry(
                sessionStateStore,
                envelopeEmitter,
                fieldPayloads,
                statusPayloads,
                pacingTelemetry,
                detailedStatusChangeDetector),
            new EvaluationCommandTelemetry(
                envelopeEmitter,
                commandPayloads,
                pacingTelemetry));
    }

    internal static JsonElement GetTaskEndData(IReadOnlyList<StructuredLogEntry> entries)
    {
        var taskEndEntry = Assert.Single(
            entries,
            entry => string.Equals(entry.Values["event"] as string, "task_end", StringComparison.Ordinal));
        var taskEndData = Assert.IsType<string>(taskEndEntry.Values["data"]);
        using var taskEndJson = JsonDocument.Parse(taskEndData);
        return taskEndJson.RootElement.Clone();
    }
}

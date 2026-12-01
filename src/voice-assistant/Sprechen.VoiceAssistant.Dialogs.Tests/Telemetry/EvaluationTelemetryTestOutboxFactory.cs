using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Sprechen.Mda.Contracts.V1.Preflight;
using Sprechen.Mda.Contracts.V1.Telemetry;
using Sprechen.Speech.App.Contracts.Services;
using Sprechen.Speech.TestDoubles;
using Sprechen.VoiceAssistant.EvaluationTelemetry;

using EvaluationTelemetryImpl = Sprechen.VoiceAssistant.EvaluationTelemetry.EvaluationTelemetry;

namespace Sprechen.VoiceAssistant.Dialogs.Tests;

internal static class EvaluationTelemetryTestOutboxFactory
{
    internal static EvaluationTelemetryEnvelopeEmitter CreateEnvelopeEmitter(
        IStudyTelemetryContext context,
        ILogger<EvaluationTelemetryImpl> logger,
        EvaluationTelemetryTaskOutbox? taskOutbox = null)
        => new(
            context,
            taskOutbox ?? Create(context, logger),
            new OperationalProbeSession());

    internal static EvaluationTelemetryTaskOutbox CreateForProbe(
        IStudyTelemetryContext studyTelemetryContext,
        IOperationalProbeSession probe,
        IEvaluationTelemetryOutboxStore store,
        IEvaluationTelemetryDeliveryTransport? transport = null,
        EvaluationTelemetryOptions? options = null)
        => Create(studyTelemetryContext, new CapturingLogger<EvaluationTelemetryImpl>(),
            new EvaluationTelemetryTestOutboxConfiguration
            {
                Store = store,
                Transport = transport,
                Options = options,
                OperationalProbeSession = probe,
            });

    internal static EvaluationTelemetryTaskOutbox Create(
        IStudyTelemetryContext studyTelemetryContext,
        ILogger<EvaluationTelemetryImpl> logger,
        EvaluationTelemetryTestOutboxConfiguration? configuration = null)
    {
        configuration ??= new EvaluationTelemetryTestOutboxConfiguration();
        var operationalProbeSession = configuration.OperationalProbeSession ?? new OperationalProbeSession();
        var payloads = new EvaluationSessionTelemetryPayloads();
        var validator = new EvaluationTelemetryCheckpointValidator(
            payloads,
            new EvaluationTelemetryCheckpointEventValidator(
                new TelemetryEnvelopeSchemaValidator()), operationalProbeSession);
        return new EvaluationTelemetryTaskOutbox(
            studyTelemetryContext,
            new EvaluationTelemetryOutboxInfrastructure(
                configuration.Store ?? new InMemoryEvaluationTelemetryOutboxStore(),
                configuration.Transport ?? new RecordingEvaluationTelemetryDeliveryTransport(),
                configuration.ExclusiveLease ?? new ImmediateEvaluationTelemetryExclusiveLease(),
                configuration.RetryDelay ?? new ImmediateEvaluationTelemetryRetryDelay(),
                Options.Create(configuration.Options ?? new EvaluationTelemetryOptions { RequireStudyContext = false }),
                logger),
            new EvaluationTelemetryStoredEventFactory(
                new EvaluationTelemetryEnvelopeSerializer(new TelemetryEnvelopeSchemaValidator()),
                payloads),
            validator, operationalProbeSession);
    }
}

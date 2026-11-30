using Sprechen.Mda.Contracts.V1.Telemetry;

using EvaluationTelemetryImpl = Sprechen.VoiceAssistant.EvaluationTelemetry.EvaluationTelemetry;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry;

internal static class EvaluationTelemetryTaskOutboxFixture
{
    internal const string CollectionName = "Evaluation telemetry task outbox";

    internal static EvaluationTelemetryTaskOutbox CreateOutbox(
        IEvaluationTelemetryOutboxStore store,
        IEvaluationTelemetryDeliveryTransport transport,
        IEvaluationTelemetryExclusiveLease? exclusiveLease = null,
        IEvaluationTelemetryRetryDelay? retryDelay = null,
        CapturingLogger<EvaluationTelemetryImpl>? logger = null)
    {
        return EvaluationTelemetryTestOutboxFactory.Create(
            new StudyTelemetryContext(),
            logger ?? new CapturingLogger<EvaluationTelemetryImpl>(),
            new EvaluationTelemetryTestOutboxConfiguration
            {
                Store = store,
                Transport = transport,
                ExclusiveLease = exclusiveLease,
                RetryDelay = retryDelay,
            });
    }

    internal static Task<EvaluationSession> StartTaskAsync(
        EvaluationTelemetryTaskOutbox outbox,
        EvaluationSession? session = null,
        EvaluationTelemetryEnvelopeIdentity? identity = null)
        => outbox.StartTaskAsync(
            session ?? Session(),
            identity ?? Identity(),
            EmptyPayload(),
            cancellationToken: CancellationToken.None);

    internal static async Task AssertRestoreFailsBeforeTransportAsync(InMemoryEvaluationTelemetryOutboxStore store)
    {
        var transport = new RecordingEvaluationTelemetryDeliveryTransport();
        var restored = CreateOutbox(store, transport);

        await Assert.ThrowsAsync<InvalidDataException>(() => StartTaskAsync(restored));

        Assert.Empty(transport.Bodies);
    }

    internal static EvaluationSession Session()
        => new("run-1", EvaluationChannel.Voice, "test-app", "form-1");

    internal static EvaluationTelemetryEnvelopeIdentity Identity()
        => new("P123", "B", "test-app", "T01", TelemetryRecordProvenances.Participant);

    // Auch Herkunft und Versuchsbedingung unterscheiden sich von der ersten Testidentität.

    internal static object EmptyPayload()
        => new Dictionary<string, object?>
        {
            [TelemetryPayloadProperties.CanonicalTransitions] = Array.Empty<object>(),
        };

    internal static TelemetryTaskEndOutcome SuccessfulOutcome()
        => new(
            TelemetryTaskEndStates.ProcessSubmitted,
            TelemetryTaskTerminationClassifications.Completed,
            TelemetryMismatchCodes.None,
            TelemetryCorrectnessBases.LogAndSystemCheck);

    internal static EvaluationTelemetryDeliveryResult Accepted()
        => new(EvaluationTelemetryDeliveryStatus.Accepted, 204);

    internal static async Task WaitUntilAsync(Func<bool> condition)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        while (!condition())
        {
            await Task.Delay(10, timeout.Token);
        }
    }
}

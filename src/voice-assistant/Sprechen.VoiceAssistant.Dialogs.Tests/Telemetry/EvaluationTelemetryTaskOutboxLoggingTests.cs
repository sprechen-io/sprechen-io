using System.Globalization;
using Sprechen.Mda.Contracts.V1.Telemetry;

using EvaluationTelemetryImpl = Sprechen.VoiceAssistant.EvaluationTelemetry.EvaluationTelemetry;

using static Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry.EvaluationTelemetryOutboxCheckpoints;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry.EvaluationTelemetryOutboxEventData;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry.EvaluationTelemetryOutboxEnvelope;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry.EvaluationTelemetryTaskOutboxFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry;

[Collection(CollectionName)]
public sealed class EvaluationTelemetryTaskOutboxLoggingTests
{
    /// <summary>
    /// Prüft die Zuordnung der Hüllfelder im Zustellungsprotokoll.
    /// </summary>
    [Fact]
    public async Task LogEnqueued_BindsEveryEnvelopeMemberToItsOwnValue()
    {
        var (enqueued, envelope) = await EmitDeliveryEnqueuedRecordAsync();

        Assert.Equal("P123", Bound(enqueued, TelemetryEnvelopeFieldNames.ParticipantId));
        Assert.Equal("B", Bound(enqueued, TelemetryEnvelopeFieldNames.Condition));
        Assert.Equal("test-app", Bound(enqueued, TelemetryEnvelopeFieldNames.ApplicationId));
        Assert.Equal("T01", Bound(enqueued, TelemetryEnvelopeFieldNames.TaskId));
        Assert.Equal(
            TelemetryRecordProvenances.Participant,
            Bound(enqueued, TelemetryEnvelopeFieldNames.RecordProvenance));
        Assert.Equal(TelemetryEventNames.TaskStart, Bound(enqueued, TelemetryEnvelopeFieldNames.Event));

        // Die erzeugten Kennungen und die Zustandsversion werden mit der gesendeten Hülle verglichen; bloße Anwesenheit würde Vertauschungen übersehen.
        Assert.Equal(
            ReadString(envelope, TelemetryEnvelopeFieldNames.EventId),
            Bound(enqueued, TelemetryEnvelopeFieldNames.EventId));
        Assert.Equal(
            ReadString(envelope, TelemetryEnvelopeFieldNames.SessionId),
            Bound(enqueued, TelemetryEnvelopeFieldNames.SessionId));
        Assert.Equal(
            ReadInt(envelope, TelemetryEnvelopeFieldNames.ClientOffsetMs).ToString(CultureInfo.InvariantCulture),
            Bound(enqueued, TelemetryEnvelopeFieldNames.ClientOffsetMs));
        Assert.Equal(
            ReadInt(envelope, TelemetryEnvelopeFieldNames.StateVersion).ToString(CultureInfo.InvariantCulture),
            Bound(enqueued, TelemetryEnvelopeFieldNames.StateVersion));
        Assert.Contains(
            TelemetryPayloadProperties.CanonicalTransitions,
            Bound(enqueued, TelemetryEnvelopeFieldNames.Data),
            StringComparison.Ordinal);
    }

    /// <summary>
    /// Unterschiedliche Werte machen vertauschte Hüllfelder im Zuordnungstest erkennbar. Die Prüfung schließt auch erzeugte Werte ein.
    /// </summary>
    [Fact]
    public async Task LogEnqueued_BindsNoTwoEnvelopeMembersToTheSameValue()
    {
        var (enqueued, _) = await EmitDeliveryEnqueuedRecordAsync();

        var collisions = enqueued.Values
            .Where(bound => !string.Equals(bound.Key, "{OriginalFormat}", StringComparison.Ordinal))
            .GroupBy(
                bound => Convert.ToString(bound.Value, CultureInfo.InvariantCulture) ?? string.Empty,
                StringComparer.Ordinal)
            .Where(group => group.Count() > 1)
            .Select(group => string.Join(
                " and ",
                group.Select(bound => bound.Key).Order(StringComparer.Ordinal))
                + $" both carry \"{group.Key}\"")
            .Order(StringComparer.Ordinal)
            .ToArray();

        Assert.True(
            collisions.Length == 0,
            "These envelope members carry the same value, so the assertions holding them cannot "
            + "tell them apart and the emit call can bind that pair in either order without "
            + $"failing anything. Give each member a value of its own:{Environment.NewLine}"
            + string.Join(Environment.NewLine, collisions));
    }

    /// <summary>
    /// Zwei unterschiedliche Eingaben prüfen, ob jedes protokollierte Hüllfeld auf seine Eingabe reagiert.
    /// </summary>
    [Fact]
    public async Task LogEnqueued_BindsNoEnvelopeMemberToAValueItsInputDidNotSupply()
    {
        var (enqueued, _) = await EmitDeliveryEnqueuedRecordAsync();
        var otherEnqueued = await EmitOtherDeliveryEnqueuedRecordAsync();

        var boundToTheProducersOwnValue = BoundValues(enqueued)
            .Where(bound => string.Equals(
                bound.Value,
                BoundValues(otherEnqueued).GetValueOrDefault(bound.Key),
                StringComparison.Ordinal))
            .Select(bound => bound.Key)
            .Order(StringComparer.Ordinal)
            .ToArray();

        Assert.True(
            boundToTheProducersOwnValue.Length == 0,
            "These envelope members carry one value under two inputs that share none, so the "
            + "emit call binds them to something of its own rather than to what it was given, "
            + "and every hold above passes on a value chosen here. Bind each member from the "
            + $"stored event the diagnostic reads:{Environment.NewLine}"
            + string.Join(Environment.NewLine, boundToTheProducersOwnValue));
    }

    /// <summary>
    /// Prüft die Vollständigkeit der protokollierten Hüllfelder getrennt von ihrer Wertzuordnung.
    /// </summary>
    [Fact]
    public async Task LogEnqueued_CarriesNoMemberBeyondTheEnvelope_AndDropsNone()
    {
        var (enqueued, _) = await EmitDeliveryEnqueuedRecordAsync();

        // OriginalFormat stammt vom Logging-Framework und gehört nicht zur Ereignishülle.
        var bound = enqueued.Values.Keys
            .Where(key => !string.Equals(key, "{OriginalFormat}", StringComparison.Ordinal))
            .ToArray();

        Assert.Equal(
            TelemetryEnvelopeFieldNames.All.OrderBy(name => name, StringComparer.Ordinal),
            bound.OrderBy(name => name, StringComparer.Ordinal));
    }

    private static async Task<(CapturingLogEntry Enqueued, string Envelope)>
        EmitDeliveryEnqueuedRecordAsync()
    {
        var logger = new CapturingLogger<EvaluationTelemetryImpl>();
        var transport = new RecordingEvaluationTelemetryDeliveryTransport();
        var outbox = CreateOutbox(
            new InMemoryEvaluationTelemetryOutboxStore(),
            transport,
            logger: logger);

        _ = await StartTaskAsync(outbox);

        var enqueued = Assert.Single(EnqueuedRecordsOf(logger));

        return (enqueued, Assert.Single(transport.Bodies));
    }

    // Die zweite Zustellung nutzt eine andere Identität und andere Ereignisdaten. Ein Folgeereignis unterscheidet auch die Zustandsversion vom ersten Testdatensatz.
    private static async Task<CapturingLogEntry> EmitOtherDeliveryEnqueuedRecordAsync()
    {
        var logger = new CapturingLogger<EvaluationTelemetryImpl>();
        var store = new InMemoryEvaluationTelemetryOutboxStore();
        var outbox = CreateOutbox(
            store,
            new RecordingEvaluationTelemetryDeliveryTransport(),
            logger: logger);

        var session = await StartTaskAsync(outbox, OtherSession(), OtherIdentity());
        await WaitUntilAsync(() => AcknowledgedEventCount(store) == 1);

        // Der Wechsel gegenüber dem vorgegebenen Ausgangszustand erhöht die Zustandsversion.
        outbox.PrimeTaskCompletionAdoption(session, OtherIdentity(), CreateIncompleteCompletionBaseline("field-9"));
        outbox.EnqueueTaskEvents(
            session,
            OtherIdentity(),
            [CreateFieldCompletionInput("field-9", completed: true)]);
        await WaitUntilAsync(() => AcknowledgedEventCount(store) == 2);

        return EnqueuedRecordsOf(logger)[^1];
    }

    private static IReadOnlyList<CapturingLogEntry> EnqueuedRecordsOf(
        CapturingLogger<EvaluationTelemetryImpl> logger)
        => logger.Entries
            .Where(entry => entry.Values.TryGetValue("{OriginalFormat}", out var format)
                && Convert.ToString(format, CultureInfo.InvariantCulture)!
                    .StartsWith("evaluation_delivery_enqueued ", StringComparison.Ordinal))
            .ToArray();

    private static IReadOnlyDictionary<string, string> BoundValues(CapturingLogEntry entry)
        => entry.Values
            .Where(bound => !string.Equals(bound.Key, "{OriginalFormat}", StringComparison.Ordinal))
            .ToDictionary(
                bound => bound.Key,
                bound => Convert.ToString(bound.Value, CultureInfo.InvariantCulture) ?? string.Empty,
                StringComparer.Ordinal);

    private static string Bound(CapturingLogEntry entry, string fieldName)
    {
        Assert.True(
            entry.Values.TryGetValue(fieldName, out var value),
            $"The enqueued record does not bind {fieldName}.");
        return Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
    }

    private static EvaluationTelemetryEnvelopeIdentity OtherIdentity()
        => new(
            "P456",
            "A",
            "other-app",
            "T02",
            TelemetryRecordProvenances.Demonstration);

    private static EvaluationSession OtherSession()
        => new("run-2", EvaluationChannel.Voice, "other-app", "form-2");
}

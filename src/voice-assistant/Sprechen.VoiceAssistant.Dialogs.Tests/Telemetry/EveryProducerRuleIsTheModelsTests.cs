using System.Text.Json;
using Sprechen.Mda.Contracts.V1.Preflight;
using Sprechen.Mda.Contracts.V1.Telemetry;
using Sprechen.VoiceAssistant.EvaluationTelemetry;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry;

/// <summary>
/// Prüft ausgewählte ungültige Hüllwerte direkt beim Serialisieren. Die Ablehnung muss Member und Schemaregel nennen; ungültige Werte dürfen nicht stillschweigend normalisiert werden.
/// </summary>
public sealed class EveryProducerRuleIsTheModelsTests
{
    private const string CanonicalEventId = "0123456789abcdef0123456789abcdef";

    public static TheoryData<ProducerRuleCase> RejectedEnvelopes
    {
        get
        {
            var identity = CanonicalIdentity();
            return new TheoryData<ProducerRuleCase>
            {
                new ProducerRuleCase("participant_id", "pattern", identity with { ParticipantId = " P123 " }),
                new ProducerRuleCase("task_id", "pattern", identity with { TaskId = " T01 " }),
                new ProducerRuleCase("application_id", "pattern", identity with { ApplicationId = " test-app " }),
                new ProducerRuleCase("record_provenance", "enum", identity with { RecordProvenance = " participant " }),
                new ProducerRuleCase("event", "const", identity) { EventName = " task_start " },
                new ProducerRuleCase("participant_id", "maxLength", identity with
                {
                    ParticipantId = "PPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPP",
                }),
                new ProducerRuleCase("task_id", "maxLength", identity with
                {
                    TaskId = "TTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTT",
                }),
                new ProducerRuleCase("application_id", "pattern", identity with { ApplicationId = "9app" }),
                new ProducerRuleCase("condition", "enum", identity with { Condition = "b" }),
                new ProducerRuleCase("condition", "enum", identity with { Condition = " B " }),
                new ProducerRuleCase("condition", "enum", identity with { Condition = "C" }),
                new ProducerRuleCase("state_version", "minimum", identity) { StateVersion = -1 },
                new ProducerRuleCase("event_id", "pattern", identity) { EventId = "0123456789ABCDEF0123456789abcdef" },
                new ProducerRuleCase("event_id", "minLength", identity) { EventId = "0123456789abcdef0123456789abcde" },
                new ProducerRuleCase("event_id", "maxLength", identity) { EventId = CanonicalEventId + "a" },
            };
        }
    }

    [Theory]
    [MemberData(nameof(RejectedEnvelopes), DisableDiscoveryEnumeration = true)]
    public void AMemberTheModelRefuses_IsRefusedByTheWriterAtThatMemberAndKeyword(ProducerRuleCase row)
    {
        var exception = Assert.Throws<JsonException>(() => Serialize(
            row.EventId, row.Identity, row.EventName, row.StateVersion, CanonicalData()));

        Assert.Contains("/" + row.Member + " " + row.Keyword, exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AnUnmodeledDataMember_IsRefusedBeforeTheLineCanBeStored()
    {
        var data = CanonicalData();
        data["leftover"] = "x";

        var exception = Assert.Throws<JsonException>(() => Serialize(
            CanonicalEventId,
            CanonicalIdentity(),
            TelemetryEventNames.TaskStart,
            1,
            data));

        Assert.Contains("/data/leftover additionalProperties", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AnEventNameTheModelDoesNotDefine_IsRefusedAndNamed()
    {
        var exception = Assert.Throws<JsonException>(() => Serialize(
            CanonicalEventId,
            CanonicalIdentity(),
            "not_an_event",
            1,
            CanonicalData()));

        Assert.Contains("not_an_event", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TheCanonicalEnvelope_IsWrittenExactlyAsItWasHanded()
    {
        var serialized = Serialize(
            CanonicalEventId,
            CanonicalIdentity(),
            TelemetryEventNames.TaskStart,
            1,
            CanonicalData());

        using var document = JsonDocument.Parse(serialized.Body);
        Assert.Equal("P123", document.RootElement.GetProperty(TelemetryEnvelopeFieldNames.ParticipantId).GetString());
        Assert.Equal("T01", document.RootElement.GetProperty(TelemetryEnvelopeFieldNames.TaskId).GetString());
        Assert.Equal(CanonicalEventId, serialized.EventId);
        Assert.Equal(TelemetryEventNames.TaskStart, serialized.EventName);
    }

    private static EvaluationTelemetrySerializedEnvelope Serialize(
        string eventId,
        EvaluationTelemetryEnvelopeIdentity identity,
        string eventName,
        int stateVersion,
        object data)
    {
        return new EvaluationTelemetryEnvelopeSerializer(new TelemetryEnvelopeSchemaValidator()).Serialize(
            eventId,
            identity,
            eventName,
            stateVersion,
            data,
            sessionId: "abcdef0123456789abcdef0123456789",
            clientOffsetMs: 0);
    }

    private static EvaluationTelemetryEnvelopeIdentity CanonicalIdentity()
        => new("P123", "B", "test-app", "T01", TelemetryRecordProvenances.Participant);

    private static Dictionary<string, object?> CanonicalData()
        => new(StringComparer.Ordinal)
        {
            [TelemetryPayloadProperties.CanonicalTransitions] = Array.Empty<object>(),
        };

    public sealed class ProducerRuleCase
    {
        internal ProducerRuleCase(string member, string keyword, EvaluationTelemetryEnvelopeIdentity identity)
        {
            Member = member;
            Keyword = keyword;
            Identity = identity;
        }

        internal string Member { get; }
        internal string Keyword { get; }
        internal EvaluationTelemetryEnvelopeIdentity Identity { get; }
        internal string EventName { get; init; } = TelemetryEventNames.TaskStart;
        internal string EventId { get; init; } = CanonicalEventId;
        internal int StateVersion { get; init; } = 1;

        public override string ToString()
            => $"/{Member} {Keyword}, {Identity}, event={EventName}, event_id={EventId}, state_version={StateVersion}";
    }
}

using System.Text.Json;
using Sprechen.Mda.Contracts.V1.Telemetry;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry;

/// <summary>
/// Prüft ausgewählte ungültige Identitätswerte gegen das kanonische Hüllschema beim Wiederanlauf. Für operational_probe kommt die Bindung an einen aktuell akzeptierten Prüfkontext hinzu.
/// </summary>
public sealed class EveryCheckpointIdentityRuleIsTheModelsTests
{
    [Theory]
    [InlineData("participant_id", "pattern", " P123 ")]
    [InlineData("participant_id", "minLength", "")]
    [InlineData("task_id", "pattern", " T01 ")]
    [InlineData("application_id", "pattern", " test-app ")]
    [InlineData("record_provenance", "enum", " participant ")]
    [InlineData("condition", "enum", "b")]
    [InlineData("condition", "enum", "C")]
    [InlineData("participant_id", "maxLength", "PPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPP")]
    [InlineData("task_id", "maxLength", "TTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTT")]
    [InlineData("application_id", "pattern", "9app")]
    // Zwei Segmente halten das Muster gültig, damit dieser Fall gezielt die Längenregel verletzt.
    [InlineData("application_id", "maxLength", "a.aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    [InlineData("application_id", "pattern", "onesegment")]
    [InlineData("application_id", "pattern", "Sample.Complex")]
    public async Task AnIdentityMemberTheModelRefuses_IsRefusedAtThatMemberAndKeyword(
        string member,
        string keyword,
        string value)
    {
        var (validator, storageKey, checkpoint) = await CheckpointIdentityScenario.RestoreAsync(member, value);

        var exception = Assert.Throws<JsonException>(() => validator.Validate(storageKey, checkpoint));

        Assert.Contains("/" + member + " " + keyword, exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TheProbeOriginClass_WithoutContextBinding_IsRefused()
    {
        var (validator, storageKey, checkpoint) = await CheckpointIdentityScenario.RestoreAsync(
            TelemetryEnvelopeFieldNames.RecordProvenance,
            TelemetryRecordProvenances.OperationalProbe);

        var exception = Assert.Throws<JsonException>(() => validator.Validate(storageKey, checkpoint));

        Assert.Contains("operational identity is not currently bound", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TheCanonicalCheckpoint_IsRestoredUnchanged()
    {
        var (validator, storageKey, checkpoint) = await CheckpointIdentityScenario.RestoreAsync();

        validator.Validate(storageKey, checkpoint);

        Assert.Equal("P123", checkpoint.Identity.ParticipantId);
    }
}

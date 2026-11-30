using Xunit;
using static Sprechen.Forms.Tests.Services.EvaluationTelemetryEventPayloadFixture;

namespace Sprechen.Forms.Tests.Services;

[Collection(nameof(EvaluationTelemetryAcceptedEventLoggerTests))]
public sealed class EvaluationTelemetryAcceptedEventLoggerInteractionDataTests
{
    private readonly EvaluationTelemetryAcceptedEventScenario _scenario = new();

    [Fact]
    public void AcceptAndLog_ManualStep_WithoutData_DoesNotLog()
    {
        var payload = CreateValidPayload() with
        {
            Event = "manual_step",
            Data = null,
        };

        var accepted = _scenario.AcceptAndLog(payload);

        Assert.False(accepted);
        Assert.Empty(_scenario.LogEntries);
    }

    [Fact]
    public void AcceptAndLog_ManualStep_WithNonStringNote_DoesNotLog()
    {
        var payload = CreateValidPayload() with
        {
            Event = "manual_step",
            Data = ParseJson("""{"note":123,"canonical_transitions":[]}"""),
        };

        var accepted = _scenario.AcceptAndLog(payload);

        Assert.False(accepted);
        Assert.Empty(_scenario.LogEntries);
    }

    [Fact]
    public void AcceptAndLog_ValueChange_WithSttConfidencePercent_Logs()
    {
        var payload = CreateValidPayload() with
        {
            Event = "value_change",
            Data = ParseJson("""{"field_id":"f1","stt_confidence":85,"canonical_transitions":[{"canonical_class":"confirmed_field_value_changed","scope":"field","object_id":"f1","resulting_state":"confirmed_changed"}]}"""),
        };

        var accepted = _scenario.AcceptAndLog(payload);

        Assert.True(accepted);
        var entry = Assert.Single(_scenario.LogEntries);
        Assert.Contains("\"stt_confidence\":85", entry);
    }

    [Fact]
    public void AcceptAndLog_ValueChange_WithOutOfRangeSttConfidence_DoesNotLog()
    {
        var payload = CreateValidPayload() with
        {
            Event = "value_change",
            Data = ParseJson("""{"field_id":"f1","stt_confidence":101,"canonical_transitions":[]}"""),
        };

        var accepted = _scenario.AcceptAndLog(payload);

        Assert.False(accepted);
        Assert.Empty(_scenario.LogEntries);
    }

    [Fact]
    public void AcceptAndLog_ValueChange_WithNonIntegerSttConfidence_DoesNotLog()
    {
        var payload = CreateValidPayload() with
        {
            Event = "value_change",
            Data = ParseJson("""{"field_id":"f1","stt_confidence":0.85,"canonical_transitions":[]}"""),
        };

        var accepted = _scenario.AcceptAndLog(payload);

        Assert.False(accepted);
        Assert.Empty(_scenario.LogEntries);
    }

    [Fact]
    public void AcceptAndLog_AmbiguityResolved_WithInvalidSignalClass_DoesNotLog()
    {
        var payload = CreateValidPayload() with
        {
            Event = "ambiguity_resolved",
            Data = ParseJson("""{"ambiguity_type":"input_vs_command","resolution_strategy":"context_default","signal_class":"unclear","result":"accepted","canonical_transitions":[]}"""),
        };

        var accepted = _scenario.AcceptAndLog(payload);

        Assert.False(accepted);
        Assert.Empty(_scenario.LogEntries);
    }

    [Fact]
    public void AcceptAndLog_AmbiguityResolved_WithUnsupportedAmbiguityType_DoesNotLog()
    {
        var payload = CreateValidPayload() with
        {
            Event = "ambiguity_resolved",
            Data = ParseJson("""{"ambiguity_type":"command_vs_input","resolution_strategy":"context_default","signal_class":"ambiguous","result":"accepted","canonical_transitions":[]}"""),
        };

        var accepted = _scenario.AcceptAndLog(payload);

        Assert.False(accepted);
        Assert.Empty(_scenario.LogEntries);
    }

    [Fact]
    public void AcceptAndLog_AmbiguityResolved_WithUnsupportedResolutionStrategy_DoesNotLog()
    {
        var payload = CreateValidPayload() with
        {
            Event = "ambiguity_resolved",
            Data = ParseJson("""{"ambiguity_type":"input_vs_command","resolution_strategy":"deterministic","signal_class":"ambiguous","result":"accepted","canonical_transitions":[]}"""),
        };

        var accepted = _scenario.AcceptAndLog(payload);

        Assert.False(accepted);
        Assert.Empty(_scenario.LogEntries);
    }

    [Fact]
    public void AcceptAndLog_InputModeChanged_WithValidData_Logs()
    {
        var payload = CreateValidPayload() with
        {
            Event = "input_mode_changed",
            Data = ParseJson("""{"from_mode":"voice","to_mode":"keyboard","field_id":"f1","trigger":"explicit_command","canonical_transitions":[]}"""),
        };

        var accepted = _scenario.AcceptAndLog(payload);

        Assert.True(accepted);
        var entry = Assert.Single(_scenario.LogEntries);
        Assert.Contains("input_mode_changed", entry);
        Assert.Contains("\"trigger\":\"explicit_command\"", entry);
    }

    [Fact]
    public void AcceptAndLog_InputModeChanged_WithUnsupportedMode_DoesNotLog()
    {
        var payload = CreateValidPayload() with
        {
            Event = "input_mode_changed",
            Data = ParseJson("""{"from_mode":"touch","to_mode":"keyboard","field_id":"f1","trigger":"explicit_command","canonical_transitions":[]}"""),
        };

        var accepted = _scenario.AcceptAndLog(payload);

        Assert.False(accepted);
        Assert.Empty(_scenario.LogEntries);
    }
}

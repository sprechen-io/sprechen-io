using Sprechen.EvaluationTelemetry.Ingestion;
using Xunit;
using static Sprechen.Forms.Tests.Services.EvaluationTelemetryEventPayloadFixture;

namespace Sprechen.Forms.Tests.Services;

[Collection(nameof(EvaluationTelemetryAcceptedEventLoggerTests))]
public sealed class EvaluationTelemetryAcceptedEventLoggerTests
{
    private readonly EvaluationTelemetryAcceptedEventScenario _scenario = new();

    [Fact]
    public void Constructor_WithNullLogger_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new EvaluationTelemetryAcceptedEventLogger(null!));
    }

    [Fact]
    public void AcceptAndLog_TaskEnd_WithRequiredData_Logs()
    {
        var payload = CreatePayloadForEvent("task_end") with { StateVersion = 10 };

        var accepted = _scenario.AcceptAndLog(payload);

        Assert.True(accepted);
        var entry = Assert.Single(_scenario.LogEntries);
        Assert.Contains("task_end", entry);
        Assert.Contains("submitted", entry);
    }

    [Fact]
    public void AcceptAndLog_ValidationErrorOpened_WithValidErrorData_Logs()
    {
        var payload = CreateValidPayload() with
        {
            Event = "validation_error_opened",
            Data = ParseJson("""{"error_code":"D-VALIDATION","severity":"error","scope":"field_group","field_group_id":"g1","trigger":"user_input","canonical_transitions":[]}"""),
        };

        var accepted = _scenario.AcceptAndLog(payload);

        Assert.True(accepted);
        var entry = Assert.Single(_scenario.LogEntries);
        Assert.Contains("validation_error_opened", entry);
        Assert.Contains("field_group", entry);
    }

    [Fact]
    public void AcceptAndLog_DestructiveCommandResolved_WithValidData_Logs()
    {
        var payload = CreateValidPayload() with
        {
            Event = "destructive_command_resolved",
            Data = ParseJson("""{"command_id":"cancel","confirmed":true,"refractory_blocked":false,"canonical_transitions":[]}"""),
        };

        var accepted = _scenario.AcceptAndLog(payload);

        Assert.True(accepted);
        var entry = Assert.Single(_scenario.LogEntries);
        Assert.Contains("destructive_command_resolved", entry);
        Assert.Contains("\"command_id\":\"cancel\"", entry);
    }

    [Fact]
    public void AcceptAndLog_BargeIn_WithValidData_Logs()
    {
        var payload = CreateValidPayload() with
        {
            Event = "barge_in",
            Data = ParseJson("""{"field_id":"f1","interrupted_prompt_id":"dialog.status","canonical_transitions":[]}"""),
        };

        var accepted = _scenario.AcceptAndLog(payload);

        Assert.True(accepted);
        var entry = Assert.Single(_scenario.LogEntries);
        Assert.Contains("barge_in", entry);
        Assert.Contains("\"interrupted_prompt_id\":\"dialog.status\"", entry);
    }
}

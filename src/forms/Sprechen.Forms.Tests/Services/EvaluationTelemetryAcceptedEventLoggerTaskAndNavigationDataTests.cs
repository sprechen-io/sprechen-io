using Xunit;
using static Sprechen.Forms.Tests.Services.EvaluationTelemetryEventPayloadFixture;

namespace Sprechen.Forms.Tests.Services;

[Collection(nameof(EvaluationTelemetryAcceptedEventLoggerTests))]
public sealed class EvaluationTelemetryAcceptedEventLoggerTaskAndNavigationDataTests
{
    private readonly EvaluationTelemetryAcceptedEventScenario _scenario = new();

    [Fact]
    public void AcceptAndLog_TaskStart_LogsWithExplicitEmptyTransitionList()
    {
        var payload = CreateValidPayload();

        var accepted = _scenario.AcceptAndLog(payload);

        Assert.True(accepted);
        var entry = Assert.Single(_scenario.LogEntries);
        Assert.Contains("task_start", entry);
        Assert.Contains("P001", entry);
        Assert.Contains("sample.checkout", entry);
        Assert.Contains("T01", entry);
        Assert.Contains("\"canonical_transitions\":[]", entry);
    }

    [Fact]
    public void AcceptAndLog_TaskStart_WithUnexpectedDataProperty_DoesNotLog()
    {
        var payload = CreateValidPayload() with
        {
            Data = ParseJson("""{"unexpected":true,"canonical_transitions":[]}"""),
        };

        var accepted = _scenario.AcceptAndLog(payload);

        Assert.False(accepted);
        Assert.Empty(_scenario.LogEntries);
    }

    [Fact]
    public void AcceptAndLog_TaskEnd_WithoutData_DoesNotLog()
    {
        var payload = CreateValidPayload() with { Event = "task_end", Data = null };

        var accepted = _scenario.AcceptAndLog(payload);

        Assert.False(accepted);
        Assert.Empty(_scenario.LogEntries);
    }

    [Fact]
    public void AcceptAndLog_TaskEnd_WithUnsupportedEndState_DoesNotLog()
    {
        var payload = CreateValidPayload() with
        {
            Event = "task_end",
            Data = ParseJson("""{"end_state":"submitted","canonical_transitions":[],"mismatch_code":"none","correctness_basis":"log_and_system_check"}"""),
        };

        var accepted = _scenario.AcceptAndLog(payload);

        Assert.False(accepted);
        Assert.Empty(_scenario.LogEntries);
    }

    [Fact]
    public void AcceptAndLog_NavigationChanged_MissingRequiredProperty_DoesNotLog()
    {
        var payload = CreateValidPayload() with
        {
            Event = "navigation_changed",
            Data = ParseJson("""{"current_field_id":"f1","current_field_group_id":"g1","navigation_index":1,"canonical_transitions":[]}"""),
        };

        var accepted = _scenario.AcceptAndLog(payload);

        Assert.False(accepted);
        Assert.Empty(_scenario.LogEntries);
    }

    [Fact]
    public void AcceptAndLog_NavigationChanged_WithUnexpectedProperty_DoesNotLog()
    {
        var payload = CreateValidPayload() with
        {
            Event = "navigation_changed",
            Data = ParseJson("""{"current_field_id":"f1","current_field_group_id":"g1","navigation_index":1,"navigation_total":5,"extra":"x","canonical_transitions":[]}"""),
        };

        var accepted = _scenario.AcceptAndLog(payload);

        Assert.False(accepted);
        Assert.Empty(_scenario.LogEntries);
    }

    [Fact]
    public void AcceptAndLog_NavigationChanged_WithRequiredData_Logs()
    {
        var payload = CreatePayloadForEvent("navigation_changed");

        var accepted = _scenario.AcceptAndLog(payload);

        Assert.True(accepted);
        var entry = Assert.Single(_scenario.LogEntries);
        Assert.Contains("navigation_changed", entry);
        Assert.Contains("navigation_total", entry);
    }

    [Fact]
    public void AcceptAndLog_StatusSnapshot_WithNestedAdditionalProperty_DoesNotLog()
    {
        var payload = CreateValidPayload() with
        {
            Event = "status_snapshot",
            Data = ParseJson("""{"navigation":{"current_field_id":"f1","current_field_group_id":"g1","navigation_index":1,"navigation_total":5,"extra":"x"},"progress":{"allFields":{"completed":1,"total":2},"requiredFieldsOnly":{"completed":1,"total":1},"fieldGroupBased":{"completed":0,"total":1}},"canonical_transitions":[]}"""),
        };

        var accepted = _scenario.AcceptAndLog(payload);

        Assert.False(accepted);
        Assert.Empty(_scenario.LogEntries);
    }

    [Fact]
    public void AcceptAndLog_StatusSnapshot_WithInvalidCounterType_DoesNotLog()
    {
        var payload = CreateValidPayload() with
        {
            Event = "status_snapshot",
            Data = ParseJson("""{"navigation":{"current_field_id":"f1","current_field_group_id":"g1","navigation_index":1,"navigation_total":5},"progress":{"allFields":{"completed":"1","total":2},"requiredFieldsOnly":{"completed":1,"total":1},"fieldGroupBased":{"completed":0,"total":1}},"canonical_transitions":[]}"""),
        };

        var accepted = _scenario.AcceptAndLog(payload);

        Assert.False(accepted);
        Assert.Empty(_scenario.LogEntries);
    }
}

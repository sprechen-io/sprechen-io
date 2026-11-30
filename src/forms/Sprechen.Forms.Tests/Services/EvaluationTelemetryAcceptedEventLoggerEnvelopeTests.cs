using Xunit;
using static Sprechen.Forms.Tests.Services.EvaluationTelemetryEventPayloadFixture;

namespace Sprechen.Forms.Tests.Services;

[Collection(nameof(EvaluationTelemetryAcceptedEventLoggerTests))]
public sealed class EvaluationTelemetryAcceptedEventLoggerEnvelopeTests
{
    private readonly EvaluationTelemetryAcceptedEventScenario _scenario = new();

    [Fact]
    public void AcceptAndLog_WithNullPayload_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => _scenario.AcceptAndLog(null!));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void AcceptAndLog_WithEmptyEvent_FailsFastBecauseNothingMeasuredThisPayload(string? eventName)
    {
        var payload = CreateValidPayload() with { Event = eventName! };

        Assert.ThrowsAny<ArgumentException>(() => _scenario.Builder.Build(payload));
        Assert.Empty(_scenario.LogEntries);
    }

    [Fact]
    public void AcceptAndLog_WithUnknownEvent_DoesNotLog()
    {
        var payload = CreateValidPayload() with { Event = "legacy_session_start" };

        var accepted = _scenario.AcceptAndLog(payload);

        Assert.False(accepted);
        Assert.Empty(_scenario.LogEntries);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("C")]
    public void AcceptAndLog_WithInvalidCondition_DoesNotLog(string? condition)
    {
        var payload = CreateValidPayload() with { Condition = condition! };

        var accepted = _scenario.AcceptAndLog(payload);

        Assert.False(accepted);
        Assert.Empty(_scenario.LogEntries);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(-100)]
    public void AcceptAndLog_WithNegativeStateVersion_DoesNotLog(int stateVersion)
    {
        var payload = CreateValidPayload() with { StateVersion = stateVersion };

        var accepted = _scenario.AcceptAndLog(payload);

        Assert.False(accepted);
        Assert.Empty(_scenario.LogEntries);
    }

    [Fact]
    public void AcceptAndLog_TaskStart_CarriesProvenanceInTheEnvelope()
    {
        var payload = CreateValidPayload();

        var accepted = _scenario.AcceptAndLog(payload);

        Assert.True(accepted);
        var entry = Assert.Single(_scenario.LogEntries);
        Assert.Contains("participant", entry);
    }

    [Fact]
    public void AcceptAndLog_TaskStart_WithTheVariantInItsData_DoesNotLog()
    {
        var payload = CreateValidPayload() with
        {
            Data = ParseJson("""{"task_variant":"v1","canonical_transitions":[]}"""),
        };

        Assert.False(_scenario.AcceptAndLog(payload));
        Assert.Empty(_scenario.LogEntries);
    }

    [Fact]
    public void AcceptAndLog_DoesNotRepairASpellingTheModelRefuses()
    {
        var payload = CreateValidPayload() with
        {
            Event = "  TASK_START  ",
            Condition = "b",
        };

        var accepted = _scenario.AcceptAndLog(payload);

        Assert.False(accepted);
        Assert.Empty(_scenario.LogEntries);
    }

    [Theory]
    [InlineData("task_start")]
    [InlineData("task_end")]
    [InlineData("navigation_changed")]
    [InlineData("field_relevance_changed")]
    [InlineData("field_completion_changed")]
    [InlineData("field_group_relevance_changed")]
    [InlineData("field_group_completion_changed")]
    [InlineData("status_snapshot")]
    [InlineData("validation_error_opened")]
    [InlineData("validation_error_cleared")]
    [InlineData("navigation_error")]
    [InlineData("stt_error")]
    [InlineData("intent_recognized")]
    [InlineData("system_feedback")]
    [InlineData("focus_change")]
    [InlineData("value_change")]
    [InlineData("manual_step")]
    [InlineData("ambiguity_resolved")]
    [InlineData("input_mode_changed")]
    [InlineData("destructive_command_resolved")]
    [InlineData("barge_in")]
    [InlineData("wake_word_listener_setup")]
    [InlineData("wake_word_acoustic_detection")]
    [InlineData("wake_word_capture_loop")]
    [InlineData("wake_word_transcription_rejection")]
    [InlineData("wake_stitch")]
    [InlineData("wake_word_miss")]
    [InlineData("wake_word_activation")]
    [InlineData("wake_word_fallback")]
    public void AcceptAndLog_AllSupportedEvents_AcceptedWhenDataIsValid(string eventName)
    {
        var payload = CreatePayloadForEvent(eventName);

        var accepted = _scenario.AcceptAndLog(payload);

        Assert.True(accepted);
        Assert.Single(_scenario.LogEntries);
        Assert.Contains(eventName, _scenario.LogEntries[0]);
        _scenario.LogEntries.Clear();
    }
}

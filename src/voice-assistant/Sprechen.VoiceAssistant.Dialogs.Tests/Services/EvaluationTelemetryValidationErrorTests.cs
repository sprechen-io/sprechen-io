using Sprechen.Mda.Contracts.V1.Telemetry;

using EvaluationTelemetryImpl = Sprechen.VoiceAssistant.EvaluationTelemetry.EvaluationTelemetry;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Services.EvaluationTelemetryTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Services;

[Collection(EvaluationTelemetryTestCollection.Name)]
public sealed class EvaluationTelemetryValidationErrorTests
{
    [Fact]
    public async Task TrackConstraintViolation_WithFieldGroupScope_MapsToLoggingScopeAndFieldGroupId()
    {
        var logger = new CapturingLogger<EvaluationTelemetryImpl>();
        var telemetry = CreateTelemetry(logger);
        var session = await telemetry.StartSessionAsync("test-app", "form-1", "de", EvaluationChannel.Voice, CancellationToken.None);

        telemetry.TrackConstraintViolation(session, "field-1", "E01", "warning", ConstraintScopes.FieldGroup, "group-1", TelemetryErrorTriggers.UserInput);

        Assert.Equal(2, logger.Entries.Count);
        var entry = logger.Entries[1];
        Assert.Equal("validation_error_opened", entry.Values["event"]);
        var data = Assert.IsType<string>(entry.Values["data"]);
        Assert.Contains("\"scope\":\"field_group\"", data, StringComparison.Ordinal);
        Assert.Contains("\"field_group_id\":\"group-1\"", data, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TrackConstraintViolation_ThenSuccessfulFieldAttempt_LogsValidationErrorCleared()
    {
        var logger = new CapturingLogger<EvaluationTelemetryImpl>();
        var telemetry = CreateTelemetry(logger);
        var session = await telemetry.StartSessionAsync("test-app", "form-1", "de", EvaluationChannel.Voice, CancellationToken.None);

        telemetry.TrackConstraintViolation(session, "field-1", "E01", "error", TelemetryErrorTriggers.UserInput);
        telemetry.TrackFieldAttempt(session, "field-1", "voice", success: true);

        Assert.Equal(5, logger.Entries.Count);
        Assert.Equal("validation_error_opened", logger.Entries[1].Values["event"]);
        Assert.Equal("value_change", logger.Entries[2].Values["event"]);
        Assert.DoesNotContain("stt_confidence", (string)logger.Entries[2].Values["data"]!);
        Assert.Equal("conversational_pacing_signal", logger.Entries[3].Values["event"]);
        Assert.Equal("validation_error_cleared", logger.Entries[4].Values["event"]);
    }

    [Theory]
    [InlineData(TelemetryErrorTriggers.Load)]
    [InlineData(TelemetryErrorTriggers.UserInput)]
    [InlineData(TelemetryErrorTriggers.SubmitAttempt)]
    [InlineData(TelemetryErrorTriggers.RuleVisibility)]
    [InlineData(TelemetryErrorTriggers.SystemRecognition)]
    public async Task TrackConstraintViolation_WritesTheTriggerTheCallingTurnNamed(string trigger)
    {
        var logger = new CapturingLogger<EvaluationTelemetryImpl>();
        var telemetry = CreateTelemetry(logger);
        var session = await telemetry.StartSessionAsync("test-app", "form-1", "de", EvaluationChannel.Voice, CancellationToken.None);

        telemetry.TrackConstraintViolation(session, "field-1", "form.required", "error", trigger);

        var entry = logger.Entries[1];
        Assert.Equal("validation_error_opened", entry.Values["event"]);
        Assert.Contains($"\"trigger\":\"{trigger}\"", (string)entry.Values["data"]!, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TrackConstraintViolation_RepeatedOnTheSameField_CountsEveryOccurrence()
    {
        var logger = new CapturingLogger<EvaluationTelemetryImpl>();
        var telemetry = CreateTelemetry(logger);
        var session = await telemetry.StartSessionAsync("test-app", "form-1", "de", EvaluationChannel.Voice, CancellationToken.None);

        for (var attempt = 0; attempt < 3; attempt += 1)
        {
            telemetry.TrackConstraintViolation(session, "field-1", "form.required", "error", TelemetryErrorTriggers.UserInput);
        }

        var opened = logger.Entries
            .Where(entry => string.Equals((string?)entry.Values["event"], "validation_error_opened", StringComparison.Ordinal))
            .ToArray();

        Assert.Equal(3, opened.Length);
        Assert.All(
            opened,
            entry => Assert.Contains("\"error_code\":\"D-VALIDATION\"", (string)entry.Values["data"]!, StringComparison.Ordinal));
    }
}

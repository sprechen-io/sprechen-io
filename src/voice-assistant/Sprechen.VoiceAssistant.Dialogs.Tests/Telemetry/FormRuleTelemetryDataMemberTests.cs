using System.Text.Json;
using Sprechen.Mda.Contracts.V1.Telemetry;
using Sprechen.Speech.App.Contracts.Services;
using Sprechen.VoiceAssistant.Dialogs.Tests.Services;

using static Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry.DataMemberTelemetryScenario;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry;

[Collection(nameof(EveryDataMemberRuleIsTheModelsTests))]
public sealed class FormRuleTelemetryDataMemberTests
{
    [Theory]
    // Interne blockierende Fehlercodes behalten eigene Format- und Längengrenzen; sie sind von den Diagnosecodes der Studienereignisse zu unterscheiden.
    [InlineData("maxLength", "EEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEE")]
    [InlineData("minLength", "")]
    [InlineData("pattern", "9_REQUIRED")]
    public async Task ABlockingErrorCodeTheModelRefuses_IsRefusedAtThatMemberAndKeyword(
        string keyword,
        string blockingErrorCode)
    {
        var telemetry = CreateTelemetry(preparedStudyRun: true);
        var session = await telemetry.StartSessionAsync("test-app", "form-1", "de", EvaluationChannel.Voice, CancellationToken.None);
        telemetry.TrackFieldAndGroupStatus(session, DetailedStatus(completed: false, blockingErrorCodes: []));

        var exception = Assert.Throws<JsonException>(() => telemetry.TrackFieldAndGroupStatus(
            session,
            DetailedStatus(completed: true, blockingErrorCodes: [blockingErrorCode])));

        Assert.Contains("/data/blocking_error_codes/0 " + keyword, exception.Message, StringComparison.Ordinal);
    }

    private static EvaluationDetailedFormStatus DetailedStatus(
        bool completed,
        string[] blockingErrorCodes)
        => new(
            [new EvaluationFieldStatus("email", "contact", Relevant: true, Required: true, completed, [.. blockingErrorCodes])],
            [new EvaluationFieldGroupStatus("contact", Relevant: true, completed, [])]);

    [Theory]
    // Das Studienereignis trägt den festgelegten Diagnosecode unabhängig vom gemeldeten internen Fehlercode.
    [InlineData(" form.required ")]
    [InlineData("9_REQUIRED")]
    [InlineData("form.required")]
    public async Task AnInternalErrorCode_NeverReachesTheStudyLine(string reportedCode)
    {
        var store = new RecordingCheckpointStore();
        var telemetry = CreateTelemetry(preparedStudyRun: true, store);
        var session = await telemetry.StartSessionAsync("test-app", "form-1", "de", EvaluationChannel.Voice, CancellationToken.None);

        telemetry.TrackConstraintViolation(
            session,
            "email",
            reportedCode,
            TelemetrySeverityLevels.Error,
            TelemetryErrorTriggers.UserInput);

        var data = store.LastDataOf(TelemetryEventNames.ValidationErrorOpened);
        Assert.Equal(TelemetryStudyDiagnosisCodes.Validation, data.GetProperty("error_code").GetString());
    }

    [Theory]
    // Ungültige Schweregrade dürfen nicht durch Normalisierung zu gültigen Fehlerereignissen werden.
    [InlineData("ERROR")]
    [InlineData(" error ")]
    [InlineData("critical")]
    [InlineData("Fehler")]
    public async Task ASeverityTheModelDoesNotState_IsRefusedInsteadOfCountedAsAnError(string severity)
    {
        await AssertRefusedAsync("severity", "enum", (telemetry, session) => telemetry.TrackConstraintViolation(
            session,
            "email",
            "form.required",
            severity,
            TelemetryErrorTriggers.UserInput));
    }

    [Theory]
    [InlineData("USER_INPUT")]
    [InlineData(" user_input ")]
    [InlineData("guessing")]
    public async Task AnErrorTriggerTheModelDoesNotState_IsRefusedAtThatMemberAndKeyword(string trigger)
    {
        await AssertRefusedAsync("trigger", "enum", (telemetry, session) => telemetry.TrackConstraintViolation(
            session,
            "email",
            "form.required",
            TelemetrySeverityLevels.Error,
            trigger));
    }

    [Theory]
    [InlineData("not_a_scope")]
    [InlineData("FIELD_GROUP")]
    [InlineData(" fieldGroup ")]
    public async Task AScopeThePairingDoesNotName_IsRefusedInsteadOfReplaced(string scope)
    {
        await AssertRefusedAsync("scope", "enum", (telemetry, session) => telemetry.TrackConstraintViolation(
            session,
            "email",
            "form.required",
            TelemetrySeverityLevels.Error,
            scope,
            fieldGroupId: null,
            TelemetryErrorTriggers.UserInput));
    }

    [Fact]
    public async Task TheCanonicalMembers_AreWrittenExactlyAsTheyWereReported()
    {
        var store = new RecordingCheckpointStore();
        var telemetry = CreateTelemetry(preparedStudyRun: true, store);
        var session = await telemetry.StartSessionAsync("test-app", "form-1", "de", EvaluationChannel.Voice, CancellationToken.None);

        telemetry.TrackConstraintViolation(
            session,
            "email",
            "form.required",
            TelemetrySeverityLevels.Error,
            ConstraintScopes.FieldGroup,
            "group-1",
            TelemetryErrorTriggers.UserInput);

        var data = store.LastDataOf(TelemetryEventNames.ValidationErrorOpened);
        Assert.Equal("email", data.GetProperty("field_id").GetString());
        Assert.Equal(TelemetryStudyDiagnosisCodes.Validation, data.GetProperty("error_code").GetString());
        Assert.Equal(TelemetrySeverityLevels.Error, data.GetProperty("severity").GetString());
        Assert.Equal("group-1", data.GetProperty("field_group_id").GetString());
        Assert.Equal(TelemetryErrorTriggers.UserInput, data.GetProperty("trigger").GetString());

        // Der interne Gültigkeitsbereich wird auf den entsprechenden Telemetriewert abgebildet.
        Assert.Equal(TelemetryScopes.FieldGroup, data.GetProperty("scope").GetString());
    }
}

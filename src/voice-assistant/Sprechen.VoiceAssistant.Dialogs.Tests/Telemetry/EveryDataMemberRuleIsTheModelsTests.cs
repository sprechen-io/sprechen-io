using Sprechen.Mda.Contracts.V1.Telemetry;
using Sprechen.Speech.App.Contracts.Services;
using Sprechen.VoiceAssistant.Dialogs.Tests.Services;

using static Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry.DataMemberTelemetryScenario;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry;

/// <summary>
/// Prüft ausgewählte ungültige Ereignisdaten an den Telemetrieaufrufen. Die Ablehnung muss Datenmember und Schemaregel nennen, statt den Wert stillschweigend zu normalisieren.
/// </summary>
[Collection(nameof(EveryDataMemberRuleIsTheModelsTests))]
public sealed class EveryDataMemberRuleIsTheModelsTests
{
    [Theory]
    [InlineData("to_mode", "enum", " keyboard ")]
    [InlineData("to_mode", "enum", "KEYBOARD")]
    [InlineData("to_mode", "enum", "morse")]
    public async Task AnInputModeTheModelDoesNotState_IsRefusedAtThatMemberAndKeyword(string member, string keyword, string toMode)
    {
        await AssertRefusedAsync(member, keyword, (telemetry, session) => telemetry.TrackInputModeChanged(
            session,
            "email",
            InputModes.Voice,
            toMode,
            TelemetryInputModeTriggers.ExplicitCommand));
    }

    [Fact]
    public async Task AnInputModeTriggerTheModelDoesNotState_IsRefusedAtThatMemberAndKeyword()
    {
        await AssertRefusedAsync("trigger", "enum", (telemetry, session) => telemetry.TrackInputModeChanged(
            session,
            "email",
            InputModes.Voice,
            InputModes.Keyboard,
            "explicit command"));
    }

    [Theory]
    [InlineData("ambiguity_type", "enum", " input_vs_command ", "context_default", "ambiguous", "accepted")]
    [InlineData("ambiguity_type", "enum", "command_vs_input", "context_default", "ambiguous", "accepted")]
    [InlineData("resolution_strategy", "enum", "input_vs_command", "CONTEXT_DEFAULT", "ambiguous", "accepted")]
    [InlineData("signal_class", "enum", "input_vs_command", "context_default", " ambiguous ", "accepted")]
    [InlineData("result", "enum", "input_vs_command", "context_default", "ambiguous", "ACCEPTED")]
    public async Task AnAmbiguityMemberTheModelDoesNotState_IsRefusedAtThatMemberAndKeyword(
        string member,
        string keyword,
        string ambiguityType,
        string resolutionStrategy,
        string signalClass,
        string result)
    {
        await AssertRefusedAsync(member, keyword, (telemetry, session) => telemetry.TrackAmbiguityResolved(
            session,
            ambiguityType,
            resolutionStrategy,
            signalClass,
            result,
            fieldId: null,
            commandId: null));
    }

    [Theory]
    [InlineData("intent", "pattern", " help ")]
    [InlineData("intent", "pattern", "   ")]
    public async Task ACommandNameTheModelRefuses_IsRefusedAtThatMemberAndKeyword(string member, string keyword, string commandId)
    {
        await AssertRefusedAsync(member, keyword, (telemetry, session) => telemetry.TrackGlobalCommand(session, commandId));
    }

    [Fact]
    public async Task ACommandNameLongerThanTheModelAllows_IsRefusedAtItsMaximum()
    {
        await AssertRefusedAsync("command_id", "maxLength", (telemetry, session) => telemetry.TrackDestructiveCommandResolved(
            session,
            new string('h', 65),
            confirmed: true));
    }

    [Theory]
    [InlineData("failure_reason", "pattern", " no_match ")]
    [InlineData("failure_reason", "pattern", "   ")]
    [InlineData("failure_reason", "type", null)]
    public async Task AFailureReasonTheModelRefuses_IsRefusedAtThatMemberAndKeyword(string member, string keyword, string failureReason)
    {
        await AssertRefusedAsync(member, keyword, (telemetry, session) =>
            telemetry.TrackCommandRecognitionFailure(session, failureReason, commandId: null));
    }

    [Fact]
    public async Task ARepairModeLongerThanTheModelAllows_IsRefusedInsteadOfShortened()
    {
        await AssertRefusedAsync(
            "repair_mode",
            "maxLength",
            (telemetry, session) => telemetry.TrackRepairAttempt(session, "email", new string('r', 129)),
            preparedStudyRun: false);
    }

    [Fact]
    public async Task ARepairModeAtTheStatedMaximum_IsWrittenWhole()
    {
        var repairMode = new string('r', 128);
        var store = new RecordingCheckpointStore();
        var telemetry = CreateTelemetry(preparedStudyRun: false, store);
        var session = await telemetry.StartSessionAsync("test-app", "form-1", "de", EvaluationChannel.Voice, CancellationToken.None);

        telemetry.TrackRepairAttempt(session, "email", repairMode);

        var data = store.LastDataOf(TelemetryEventNames.ConversationalPacingSignal);
        Assert.Equal(repairMode, data.GetProperty("repair_mode").GetString());
    }
}

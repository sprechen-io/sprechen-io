using System.Text.Json;
using Sprechen.Mda.Contracts.V1.Telemetry;

using static Sprechen.VoiceAssistant.Dialogs.Tests.Services.EvaluationTelemetryTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Services;

[Collection(EvaluationTelemetryTestCollection.Name)]
public sealed class EvaluationTelemetryCommandTests
{
    [Fact]
    public async Task ConversationalPacingSignal_IsNotEmittedInAStudyRun()
    {
        // Bei gesetztem Studienkontext wird das zusätzliche Diagnosesignal zum Dialogtempo nicht ausgegeben.
        var studyContext = new TestStudyTelemetryContext("P123");
        var (telemetry, session, logger) = await StartCapturedSessionAsync(EvaluationChannel.Voice, studyTelemetryContext: studyContext);

        telemetry.TrackGlobalCommand(session, "help");

        Assert.DoesNotContain(
            logger.Entries,
            entry => string.Equals(entry.Values["event"] as string, "conversational_pacing_signal", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ConversationalPacingSignal_IsStillEmittedOutsideAStudyRun()
    {
        // Ohne Studienkontext bleibt das Diagnosesignal zum Dialogtempo verfügbar.
        var (telemetry, session, logger) = await StartCapturedSessionAsync(EvaluationChannel.Voice);

        telemetry.TrackGlobalCommand(session, "help");

        Assert.Contains(
            logger.Entries,
            entry => string.Equals(entry.Values["event"] as string, "conversational_pacing_signal", StringComparison.Ordinal));
    }

    [Fact]
    public async Task TrackGlobalCommand_LogsIntentRecognized()
    {
        var (telemetry, session, logger) = await StartCapturedSessionAsync(EvaluationChannel.Html);

        telemetry.TrackGlobalCommand(session, "help");

        Assert.Equal(2, logger.Entries.Count);
        var data = AssertEventData(logger.Entries[1], "intent_recognized");
        Assert.Contains("\"intent\":\"help\"", data, StringComparison.Ordinal);
        using var document = JsonDocument.Parse(data);
        AssertJsonObjectPropertyNames(document.RootElement, "intent");
    }

    [Theory]
    [InlineData("help", "help_request")]
    [InlineData("repeat", "repeat_request")]
    public async Task TrackGlobalCommand_ForPacingCommands_LogsConversationalPacingSignal(
        string commandId,
        string expectedSignalType)
    {
        var (telemetry, session, logger) = await StartCapturedSessionAsync(EvaluationChannel.Voice);

        telemetry.TrackGlobalCommand(session, commandId);

        Assert.Equal(3, logger.Entries.Count);
        Assert.Equal("intent_recognized", logger.Entries[1].Values["event"]);
        using var document = ParseEventData(logger.Entries[2], "conversational_pacing_signal");
        AssertJsonObjectPropertyNames(document.RootElement, "signal_type", "command_id");
        Assert.Equal(expectedSignalType, document.RootElement.GetProperty("signal_type").GetString());
        Assert.Equal(commandId, document.RootElement.GetProperty("command_id").GetString());
    }

    [Fact]
    public async Task TrackGlobalCommand_ForNonPacingCommand_DoesNotLogConversationalPacingSignalOrRetry()
    {
        var (telemetry, session, logger) = await StartCapturedSessionAsync(EvaluationChannel.Voice);

        telemetry.TrackStateEntry(session, "LISTENING");
        telemetry.TrackGlobalCommand(session, "status");
        telemetry.TrackStateEntry(session, "LISTENING");

        Assert.Equal(2, logger.Entries.Count);
        Assert.Equal("intent_recognized", logger.Entries[1].Values["event"]);
        Assert.DoesNotContain(logger.Entries, entry =>
            entry.Values["event"] is string eventName
            && string.Equals(eventName, "conversational_pacing_signal", StringComparison.Ordinal));
    }

    [Fact]
    public async Task TrackCommandRecognitionFailure_LogsCommandRecognitionFailedEvent()
    {
        var (telemetry, session, logger) = await StartCapturedSessionAsync(EvaluationChannel.Voice);

        telemetry.TrackCommandRecognitionFailure(session, "low_stt_confidence", commandId: "next");

        Assert.Equal(3, logger.Entries.Count);
        using var document = ParseEventData(logger.Entries[1], "command_recognition_failed");
        AssertJsonObjectPropertyNames(document.RootElement, "failure_reason", "command_id");
        Assert.Equal("low_stt_confidence", document.RootElement.GetProperty("failure_reason").GetString());
        Assert.Equal("next", document.RootElement.GetProperty("command_id").GetString());

        using var pacingDocument = ParseEventData(logger.Entries[2], "conversational_pacing_signal");
        AssertJsonObjectPropertyNames(pacingDocument.RootElement, "signal_type", "command_id", "failure_reason");
        Assert.Equal("command_recognition_failure", pacingDocument.RootElement.GetProperty("signal_type").GetString());
    }

    [Fact]
    public async Task TrackCommandRecognitionFailure_WithoutCommandId_OmitsCommandId()
    {
        var (telemetry, session, logger) = await StartCapturedSessionAsync(EvaluationChannel.Voice);

        telemetry.TrackCommandRecognitionFailure(session, "unknown_command", commandId: null);

        Assert.Equal(3, logger.Entries.Count);
        using var document = ParseEventData(logger.Entries[1], "command_recognition_failed");
        AssertJsonObjectPropertyNames(document.RootElement, "failure_reason");
        Assert.Equal("unknown_command", document.RootElement.GetProperty("failure_reason").GetString());

        using var pacingDocument = ParseEventData(logger.Entries[2], "conversational_pacing_signal");
        AssertJsonObjectPropertyNames(pacingDocument.RootElement, "signal_type", "failure_reason");
        Assert.Equal("command_recognition_failure", pacingDocument.RootElement.GetProperty("signal_type").GetString());
    }

    [Fact]
    public async Task TrackDestructiveCommandResolved_LogsDestructiveCommandResolvedEvent()
    {
        var (telemetry, session, logger) = await StartCapturedSessionAsync(EvaluationChannel.Voice);

        telemetry.TrackDestructiveCommandResolved(session, "cancel", confirmed: false, refractoryBlocked: true);

        Assert.Equal(2, logger.Entries.Count);
        var data = AssertEventData(logger.Entries[1], "destructive_command_resolved");
        Assert.Contains("\"command_id\":\"cancel\"", data, StringComparison.Ordinal);
        Assert.Contains("\"confirmed\":false", data, StringComparison.Ordinal);
        Assert.Contains("\"refractory_blocked\":true", data, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TrackAmbiguityResolved_LogsAmbiguityResolvedEvent()
    {
        var (telemetry, session, logger) = await StartCapturedSessionAsync(EvaluationChannel.Voice);

        telemetry.TrackAmbiguityResolved(
            session,
            ambiguityType: "input_vs_command",
            resolutionStrategy: "context_default",
            signalClass: "ambiguous",
            result: "accepted",
            fieldId: "name",
            commandId: "next");

        Assert.Equal(2, logger.Entries.Count);
        var data = AssertEventData(logger.Entries[1], "ambiguity_resolved");
        Assert.Contains("\"ambiguity_type\":\"input_vs_command\"", data, StringComparison.Ordinal);
        Assert.Contains("\"resolution_strategy\":\"context_default\"", data, StringComparison.Ordinal);
        Assert.Contains("\"signal_class\":\"ambiguous\"", data, StringComparison.Ordinal);
        Assert.Contains("\"result\":\"accepted\"", data, StringComparison.Ordinal);
        Assert.Contains("\"field_id\":\"name\"", data, StringComparison.Ordinal);
        Assert.Contains("\"command_id\":\"next\"", data, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(CommandSignalClass.Clear)]
    [InlineData(CommandSignalClass.Ambiguous)]
    [InlineData(CommandSignalClass.NoCommand)]
    public async Task TrackAmbiguityResolved_AcceptsAllValidSignalClasses(string signalClass)
    {
        var (telemetry, session, logger) = await StartCapturedSessionAsync(EvaluationChannel.Voice);

        telemetry.TrackAmbiguityResolved(
            session,
            ambiguityType: "input_vs_command",
            resolutionStrategy: "context_default",
            signalClass: signalClass,
            result: "accepted",
            fieldId: "name",
            commandId: null);

        Assert.Equal(2, logger.Entries.Count);
        var entry = logger.Entries[1];
        var data = Assert.IsType<string>(entry.Values["data"]);
        Assert.Contains($"\"signal_class\":\"{signalClass}\"", data, StringComparison.Ordinal);
    }
}

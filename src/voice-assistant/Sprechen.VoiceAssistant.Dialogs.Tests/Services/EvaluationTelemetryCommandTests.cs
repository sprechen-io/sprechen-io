using System.Text.Json;
using Sprechen.Mda.Contracts.V1.Telemetry;

using EvaluationTelemetryImpl = Sprechen.VoiceAssistant.EvaluationTelemetry.EvaluationTelemetry;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Services.EvaluationTelemetryTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Services;

[Collection(EvaluationTelemetryTestCollection.Name)]
public sealed class EvaluationTelemetryCommandTests
{
    [Fact]
    public async Task ConversationalPacingSignal_IsNotEmittedInAStudyRun()
    {
        // Bei gesetztem Studienkontext wird das zusätzliche Diagnosesignal zum Dialogtempo nicht ausgegeben.
        var logger = new CapturingLogger<EvaluationTelemetryImpl>();
        var studyContext = new TestStudyTelemetryContext("P123");
        var telemetry = CreateTelemetry(logger, studyContext);
        var session = await telemetry.StartSessionAsync(
            "test-app",
            "form-1",
            "de",
            EvaluationChannel.Voice,
            CancellationToken.None);

        telemetry.TrackGlobalCommand(session, "help");

        Assert.DoesNotContain(
            logger.Entries,
            entry => string.Equals(entry.Values["event"] as string, "conversational_pacing_signal", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ConversationalPacingSignal_IsStillEmittedOutsideAStudyRun()
    {
        // Ohne Studienkontext bleibt das Diagnosesignal zum Dialogtempo verfügbar.
        var logger = new CapturingLogger<EvaluationTelemetryImpl>();
        var telemetry = CreateTelemetry(logger);
        var session = await telemetry.StartSessionAsync(
            "test-app",
            "form-1",
            "de",
            EvaluationChannel.Voice,
            CancellationToken.None);

        telemetry.TrackGlobalCommand(session, "help");

        Assert.Contains(
            logger.Entries,
            entry => string.Equals(entry.Values["event"] as string, "conversational_pacing_signal", StringComparison.Ordinal));
    }

    [Fact]
    public async Task TrackGlobalCommand_LogsIntentRecognized()
    {
        var logger = new CapturingLogger<EvaluationTelemetryImpl>();
        var telemetry = CreateTelemetry(logger);
        var session = await telemetry.StartSessionAsync("test-app", "form-1", "de", EvaluationChannel.Html, CancellationToken.None);

        telemetry.TrackGlobalCommand(session, "help");

        Assert.Equal(2, logger.Entries.Count);
        var entry = logger.Entries[1];
        Assert.Equal("intent_recognized", entry.Values["event"]);
        var data = Assert.IsType<string>(entry.Values["data"]);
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
        var logger = new CapturingLogger<EvaluationTelemetryImpl>();
        var telemetry = CreateTelemetry(logger);
        var session = await telemetry.StartSessionAsync("test-app", "form-1", "de", EvaluationChannel.Voice, CancellationToken.None);

        telemetry.TrackGlobalCommand(session, commandId);

        Assert.Equal(3, logger.Entries.Count);
        Assert.Equal("intent_recognized", logger.Entries[1].Values["event"]);
        var entry = logger.Entries[2];
        Assert.Equal("conversational_pacing_signal", entry.Values["event"]);
        var data = Assert.IsType<string>(entry.Values["data"]);
        using var document = JsonDocument.Parse(data);
        AssertJsonObjectPropertyNames(document.RootElement, "signal_type", "command_id");
        Assert.Equal(expectedSignalType, document.RootElement.GetProperty("signal_type").GetString());
        Assert.Equal(commandId, document.RootElement.GetProperty("command_id").GetString());
    }

    [Fact]
    public async Task TrackGlobalCommand_ForNonPacingCommand_DoesNotLogConversationalPacingSignalOrRetry()
    {
        var logger = new CapturingLogger<EvaluationTelemetryImpl>();
        var telemetry = CreateTelemetry(logger);
        var session = await telemetry.StartSessionAsync("test-app", "form-1", "de", EvaluationChannel.Voice, CancellationToken.None);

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
        var logger = new CapturingLogger<EvaluationTelemetryImpl>();
        var telemetry = CreateTelemetry(logger);
        var session = await telemetry.StartSessionAsync("test-app", "form-1", "de", EvaluationChannel.Voice, CancellationToken.None);

        telemetry.TrackCommandRecognitionFailure(session, "low_stt_confidence", commandId: "next");

        Assert.Equal(3, logger.Entries.Count);
        var entry = logger.Entries[1];
        Assert.Equal("command_recognition_failed", entry.Values["event"]);
        var data = Assert.IsType<string>(entry.Values["data"]);
        using var document = JsonDocument.Parse(data);
        AssertJsonObjectPropertyNames(document.RootElement, "failure_reason", "command_id");
        Assert.Equal("low_stt_confidence", document.RootElement.GetProperty("failure_reason").GetString());
        Assert.Equal("next", document.RootElement.GetProperty("command_id").GetString());

        var pacingEntry = logger.Entries[2];
        Assert.Equal("conversational_pacing_signal", pacingEntry.Values["event"]);
        var pacingData = Assert.IsType<string>(pacingEntry.Values["data"]);
        using var pacingDocument = JsonDocument.Parse(pacingData);
        AssertJsonObjectPropertyNames(pacingDocument.RootElement, "signal_type", "command_id", "failure_reason");
        Assert.Equal("command_recognition_failure", pacingDocument.RootElement.GetProperty("signal_type").GetString());
    }

    [Fact]
    public async Task TrackCommandRecognitionFailure_WithoutCommandId_OmitsCommandId()
    {
        var logger = new CapturingLogger<EvaluationTelemetryImpl>();
        var telemetry = CreateTelemetry(logger);
        var session = await telemetry.StartSessionAsync("test-app", "form-1", "de", EvaluationChannel.Voice, CancellationToken.None);

        telemetry.TrackCommandRecognitionFailure(session, "unknown_command", commandId: null);

        Assert.Equal(3, logger.Entries.Count);
        var entry = logger.Entries[1];
        Assert.Equal("command_recognition_failed", entry.Values["event"]);
        var data = Assert.IsType<string>(entry.Values["data"]);
        using var document = JsonDocument.Parse(data);
        AssertJsonObjectPropertyNames(document.RootElement, "failure_reason");
        Assert.Equal("unknown_command", document.RootElement.GetProperty("failure_reason").GetString());

        var pacingEntry = logger.Entries[2];
        Assert.Equal("conversational_pacing_signal", pacingEntry.Values["event"]);
        var pacingData = Assert.IsType<string>(pacingEntry.Values["data"]);
        using var pacingDocument = JsonDocument.Parse(pacingData);
        AssertJsonObjectPropertyNames(pacingDocument.RootElement, "signal_type", "failure_reason");
        Assert.Equal("command_recognition_failure", pacingDocument.RootElement.GetProperty("signal_type").GetString());
    }

    [Fact]
    public async Task TrackDestructiveCommandResolved_LogsDestructiveCommandResolvedEvent()
    {
        var logger = new CapturingLogger<EvaluationTelemetryImpl>();
        var telemetry = CreateTelemetry(logger);
        var session = await telemetry.StartSessionAsync("test-app", "form-1", "de", EvaluationChannel.Voice, CancellationToken.None);

        telemetry.TrackDestructiveCommandResolved(session, "cancel", confirmed: false, refractoryBlocked: true);

        Assert.Equal(2, logger.Entries.Count);
        var entry = logger.Entries[1];
        Assert.Equal("destructive_command_resolved", entry.Values["event"]);
        var data = Assert.IsType<string>(entry.Values["data"]);
        Assert.Contains("\"command_id\":\"cancel\"", data, StringComparison.Ordinal);
        Assert.Contains("\"confirmed\":false", data, StringComparison.Ordinal);
        Assert.Contains("\"refractory_blocked\":true", data, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TrackAmbiguityResolved_LogsAmbiguityResolvedEvent()
    {
        var logger = new CapturingLogger<EvaluationTelemetryImpl>();
        var telemetry = CreateTelemetry(logger);
        var session = await telemetry.StartSessionAsync("test-app", "form-1", "de", EvaluationChannel.Voice, CancellationToken.None);

        telemetry.TrackAmbiguityResolved(
            session,
            ambiguityType: "input_vs_command",
            resolutionStrategy: "context_default",
            signalClass: "ambiguous",
            result: "accepted",
            fieldId: "name",
            commandId: "next");

        Assert.Equal(2, logger.Entries.Count);
        var entry = logger.Entries[1];
        Assert.Equal("ambiguity_resolved", entry.Values["event"]);
        var data = Assert.IsType<string>(entry.Values["data"]);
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
        var logger = new CapturingLogger<EvaluationTelemetryImpl>();
        var telemetry = CreateTelemetry(logger);
        var session = await telemetry.StartSessionAsync("test-app", "form-1", "de", EvaluationChannel.Voice, CancellationToken.None);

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

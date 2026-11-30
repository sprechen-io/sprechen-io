using System.Text.Json;
using Sprechen.Mda.Contracts.V1.Telemetry;

using EvaluationTelemetryImpl = Sprechen.VoiceAssistant.EvaluationTelemetry.EvaluationTelemetry;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Services.EvaluationTelemetryTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Services;

[Collection(EvaluationTelemetryTestCollection.Name)]
public sealed class EvaluationTelemetryTaskLifecycleTests
{
    [Fact]
    public async Task StartSession_EmitsTaskStart()
    {
        var logger = new CapturingLogger<EvaluationTelemetryImpl>();
        var telemetry = CreateTelemetry(logger);

        var session = await telemetry.StartSessionAsync("test-app", "form-1", "de", EvaluationChannel.Voice, CancellationToken.None);

        Assert.Equal("test-app", session.ApplicationId);
        Assert.Equal("form-1", session.FormId);
        var entry = Assert.Single(logger.Entries);
        Assert.Equal("task_start", entry.Values["event"]);
        Assert.Equal("B", entry.Values["condition"]);
        Assert.Equal("test-app", entry.Values["application_id"]);
        Assert.Equal(TelemetryEnvelopeContextDefaults.UnknownParticipantId, entry.Values["participant_id"]);
        Assert.Equal(TelemetryRecordProvenances.Demonstration, entry.Values["record_provenance"]);
        Assert.Equal(1, entry.Values["state_version"]);
    }

    [Fact]
    public async Task StartSession_WithStudyContext_UsesParticipantAndTheRunningFormAsTask()
    {
        var logger = new CapturingLogger<EvaluationTelemetryImpl>();
        var studyContext = new TestStudyTelemetryContext("P123");
        var telemetry = CreateTelemetry(logger, studyContext);

        var session = await telemetry.StartSessionAsync("test-app", "form-1", "de", EvaluationChannel.Voice, CancellationToken.None);
        telemetry.TrackGlobalCommand(session, "status");

        Assert.Equal(2, logger.Entries.Count);

        var startEntry = logger.Entries[0];
        Assert.Equal("P123", startEntry.Values["participant_id"]);
        Assert.Equal("test-app", startEntry.Values["application_id"]);
        Assert.Equal("form-1", startEntry.Values["task_id"]);
        Assert.Equal(TelemetryRecordProvenances.Participant, startEntry.Values["record_provenance"]);
        // task_start trägt keine ereignisspezifischen Nutzdaten und übernimmt keinen Formularzustand.
        // Die gemeinsame Übergangsliste bleibt deshalb leer.
        Assert.Equal("{\"canonical_transitions\":[]}", Assert.IsType<string>(startEntry.Values["data"]));

        // Auch das folgende Befehlsereignis trägt die Zuordnung zu Person, Anwendung und Aufgabe.
        var commandEntry = logger.Entries[1];
        Assert.Equal("P123", commandEntry.Values["participant_id"]);
        Assert.Equal("test-app", commandEntry.Values["application_id"]);
        Assert.Equal("form-1", commandEntry.Values["task_id"]);
        Assert.Equal(TelemetryRecordProvenances.Participant, commandEntry.Values["record_provenance"]);
    }

    [Fact]
    public async Task EndSession_EmitsTaskEndWithSubmittedOutcome()
    {
        var logger = new CapturingLogger<EvaluationTelemetryImpl>();
        var telemetry = CreateTelemetry(logger);
        var session = await telemetry.StartSessionAsync("test-app", "form-1", "de", EvaluationChannel.Voice, CancellationToken.None);

        await telemetry.EndSessionAsync(
            session,
            EvaluationOutcome.Submitted,
            new EvaluationTaskCompletion(3, 3, 0, ParticipantTaskTerminationClassification.Completed, TelemetryMismatchCodes.None),
            CancellationToken.None);
        await WaitForEntriesAsync(logger, 2);

        Assert.Equal(2, logger.Entries.Count);
        var endEntry = logger.Entries[1];
        Assert.Equal("task_end", endEntry.Values["event"]);
        var data = Assert.IsType<string>(endEntry.Values["data"]);
        Assert.Contains("\"end_state\":\"process_submitted\"", data, StringComparison.Ordinal);
    }

    [Fact]
    public async Task EndSession_WhenTheTargetIsReachedWithoutSubmitting_RecordsAReachedTarget()
    {
        // Ein erreichtes Aufgabenziel kann auch ohne Absenden des gesamten Ablaufs gemeldet werden.
        var logger = new CapturingLogger<EvaluationTelemetryImpl>();
        var telemetry = CreateTelemetry(logger);
        var session = await telemetry.StartSessionAsync("test-app", "form-1", "de", EvaluationChannel.Voice, CancellationToken.None);

        await telemetry.EndSessionAsync(
            session,
            EvaluationOutcome.Aborted,
            new EvaluationTaskCompletion(4, 4, 0, ParticipantTaskTerminationClassification.SessionAbandoned, TelemetryMismatchCodes.None),
            CancellationToken.None);
        await WaitForEntriesAsync(logger, 2);

        var endEntry = logger.Entries[^1];
        var data = Assert.IsType<string>(endEntry.Values["data"]);
        Assert.Contains("\"end_state\":\"task_target_reached\"", data, StringComparison.Ordinal);
    }

    [Fact]
    public void ParticipantTaskTerminationClassification_ContainsOnlyParticipantValues()
    {
        Assert.Equal(
            [
                ParticipantTaskTerminationClassification.Completed,
                ParticipantTaskTerminationClassification.ParticipantCancelled,
                ParticipantTaskTerminationClassification.SessionAbandoned,
                ParticipantTaskTerminationClassification.TechnicalFailure,
            ],
            Enum.GetValues<ParticipantTaskTerminationClassification>());
        Assert.DoesNotContain(
            TelemetryTaskTerminationClassifications.StudyDirectedAbort,
            Enum.GetValues<ParticipantTaskTerminationClassification>()
                .Select(classification => classification.ToModelValue()));
    }

    [Fact]
    public async Task EndSession_CountsTheStepsTheProducerItselfRecorded()
    {
        // Die Prüfung liest die vom Telemetrieerzeuger protokollierten Fokusübergänge
        // und leitet deren Anzahl daraus ab.
        var logger = new CapturingLogger<EvaluationTelemetryImpl>();
        var telemetry = CreateTelemetry(logger, new TestStudyTelemetryContext("P123"));
        var session = await telemetry.StartSessionAsync("test-app", "form-1", "de", EvaluationChannel.Voice, CancellationToken.None);

        telemetry.TrackFieldFocus(session, "contactEmail");
        telemetry.TrackFieldFocus(session, "contactPhone");

        await telemetry.EndSessionAsync(
            session,
            EvaluationOutcome.Submitted,
            new EvaluationTaskCompletion(2, 2, 0, ParticipantTaskTerminationClassification.Completed, TelemetryMismatchCodes.None),
            CancellationToken.None);
        await WaitForEntriesAsync(logger, 4);

        Assert.Equal(
            ["task_start", "focus_change", "focus_change", "task_end"],
            logger.Entries.Select(entry => Assert.IsType<string>(entry.Values["event"])).ToArray());
        Assert.All(logger.Entries, entry =>
        {
            Assert.Equal("P123", entry.Values["participant_id"]);
            Assert.Equal("test-app", entry.Values["application_id"]);
            Assert.Equal("form-1", entry.Values["task_id"]);
            Assert.Equal(TelemetryRecordProvenances.Participant, entry.Values["record_provenance"]);
        });

        AssertFocusTransition(logger.Entries[1], "contactEmail");
        AssertFocusTransition(logger.Entries[2], "contactPhone");

        var data = Assert.IsType<string>(logger.Entries[^1].Values["data"]);
        using var document = JsonDocument.Parse(data);
        Assert.Empty(document.RootElement.GetProperty("canonical_transitions").EnumerateArray());
        Assert.Equal(2, DeduplicatedStepCount(logger.Entries));
    }

    [Fact]
    public async Task EndSession_WhenARequiredFieldIsStillOpen_WritesTheSuppliedMismatchCode()
    {
        var logger = new CapturingLogger<EvaluationTelemetryImpl>();
        var telemetry = CreateTelemetry(logger);
        var session = await telemetry.StartSessionAsync("test-app", "form-1", "de", EvaluationChannel.Voice, CancellationToken.None);

        // Das übergebene Ergebnis meldet Absenden, obwohl noch erforderliche Felder offen sind.
        // Die Telemetrie schreibt den gelieferten Abweichungscode und leitet ihn nicht aus den Zählern ab.
        await telemetry.EndSessionAsync(
            session,
            EvaluationOutcome.Submitted,
            new EvaluationTaskCompletion(4, 2, 0, ParticipantTaskTerminationClassification.Completed, TelemetryMismatchCodes.MissingRequired),
            CancellationToken.None);
        await WaitForEntriesAsync(logger, 2);

        var data = Assert.IsType<string>(logger.Entries[^1].Values["data"]);
        using var document = JsonDocument.Parse(data);
        Assert.Equal("process_submitted", document.RootElement.GetProperty("end_state").GetString());
        Assert.Equal(TelemetryMismatchCodes.MissingRequired, document.RootElement.GetProperty("mismatch_code").GetString());
        Assert.Equal(TelemetryCorrectnessBases.LogAndSystemCheck, document.RootElement.GetProperty("correctness_basis").GetString());
        AssertJsonObjectPropertyNames(document.RootElement, "end_state", "mismatch_code", "correctness_basis");
    }

    [Fact]
    public async Task EndSession_AfterRepairAttempt_EmitsTaskEnd()
    {
        var logger = new CapturingLogger<EvaluationTelemetryImpl>();
        var telemetry = CreateTelemetry(logger);
        var session = await telemetry.StartSessionAsync("test-app", "form-1", "de", EvaluationChannel.Voice, CancellationToken.None);

        telemetry.TrackRepairAttempt(session, "field-1", "no_input");
        await telemetry.EndSessionAsync(
            session,
            EvaluationOutcome.Submitted,
            new EvaluationTaskCompletion(3, 3, 0, ParticipantTaskTerminationClassification.Completed, TelemetryMismatchCodes.None),
            CancellationToken.None);
        await WaitForEntriesAsync(logger, 4);

        Assert.Equal(4, logger.Entries.Count);
        var endEntry = logger.Entries[3];
        Assert.Equal("task_end", endEntry.Values["event"]);
        var data = Assert.IsType<string>(endEntry.Values["data"]);
        Assert.Contains("\"end_state\":\"process_submitted\"", data, StringComparison.Ordinal);
    }

    private static async Task WaitForEntriesAsync(
        CapturingLogger<EvaluationTelemetryImpl> logger,
        int expectedCount)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(2));
        while (logger.Entries.Count < expectedCount)
        {
            await Task.Delay(10, timeout.Token);
        }
    }

    private static void AssertFocusTransition(CapturingLogEntry entry, string expectedFieldId)
    {
        var data = Assert.IsType<string>(entry.Values["data"]);
        using var document = JsonDocument.Parse(data);
        var transition = Assert.Single(document.RootElement.GetProperty("canonical_transitions").EnumerateArray());
        Assert.Equal(TelemetryCanonicalClasses.FieldTargetChanged, transition.GetProperty("canonical_class").GetString());
        Assert.Equal(TelemetryTransitionScopes.Field, transition.GetProperty("scope").GetString());
        Assert.Equal(expectedFieldId, transition.GetProperty("object_id").GetString());
        Assert.Equal(TelemetryResultingStates.Targeted, transition.GetProperty("resulting_state").GetString());
    }
}

using Sprechen.Mda.Contracts.V1.Telemetry;

using EvaluationTelemetryImpl = Sprechen.VoiceAssistant.EvaluationTelemetry.EvaluationTelemetry;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Services.EvaluationTelemetryTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Services;

[Collection(EvaluationTelemetryTestCollection.Name)]
public sealed class EvaluationTelemetryFieldStateTests
{
    [Fact]
    public async Task TrackFieldAndGroupStatus_EmitsChangeEventsAndDiffs()
    {
        var logger = new CapturingLogger<EvaluationTelemetryImpl>();
        var telemetry = CreateTelemetry(logger);
        var session = await telemetry.StartSessionAsync("test-app", "form-1", "de", EvaluationChannel.Voice, CancellationToken.None);

        var firstSnapshot = new FormDetailedStatusSnapshot(
            Fields:
            [
                new FormFieldStatusSnapshot(
                    FieldId: "field-1",
                    FieldGroupId: "group-1",
                    Relevant: true,
                    Required: true,
                    Completed: false,
                    BlockingErrorCodes: ["E01"]),
                new FormFieldStatusSnapshot(
                    FieldId: "field-2",
                    FieldGroupId: "group-2",
                    Relevant: true,
                    Required: true,
                    Completed: false,
                    BlockingErrorCodes: ["E02"])
            ],
            FieldGroups:
            [
                new FormFieldGroupStatusSnapshot(
                    FieldGroupId: "group-1",
                    Relevant: true,
                    Completed: false,
                    OpenGroupErrorCodes: ["E01"]),
                new FormFieldGroupStatusSnapshot(
                    FieldGroupId: "group-2",
                    Relevant: true,
                    Completed: false,
                    OpenGroupErrorCodes: ["E02"])
            ]);

        var secondSnapshot = new FormDetailedStatusSnapshot(
            Fields:
            [
                new FormFieldStatusSnapshot(
                    FieldId: "field-1",
                    FieldGroupId: "group-1",
                    Relevant: true,
                    Required: true,
                    Completed: true,
                    BlockingErrorCodes: []),
                new FormFieldStatusSnapshot(
                    FieldId: "field-2",
                    FieldGroupId: "group-2",
                    Relevant: true,
                    Required: true,
                    Completed: true,
                    BlockingErrorCodes: [])
            ],
            FieldGroups:
            [
                new FormFieldGroupStatusSnapshot(
                    FieldGroupId: "group-1",
                    Relevant: true,
                    Completed: true,
                    OpenGroupErrorCodes: []),
                new FormFieldGroupStatusSnapshot(
                    FieldGroupId: "group-2",
                    Relevant: true,
                    Completed: true,
                    OpenGroupErrorCodes: [])
            ]);

        telemetry.TrackFieldAndGroupStatus(session, firstSnapshot.ToEvaluationDetailedStatus());
        telemetry.TrackFieldAndGroupStatus(session, secondSnapshot.ToEvaluationDetailedStatus());
        await telemetry.EndSessionAsync(
            session,
            EvaluationOutcome.Submitted,
            new EvaluationTaskCompletion(2, 2, 0, ParticipantTaskTerminationClassification.Completed, TelemetryMismatchCodes.None),
            CancellationToken.None);

        Assert.DoesNotContain(logger.Entries, entry =>
            string.Equals(Convert.ToString(entry.Values["event"]), "validation_error_opened", StringComparison.Ordinal));
        var completionEvents = logger.Entries
            .Where(entry => entry.Values["event"] is TelemetryEventNames.FieldCompletionChanged
                or TelemetryEventNames.FieldGroupCompletionChanged)
            .ToArray();
        Assert.Equal(4, completionEvents.Length);
        Assert.All(completionEvents, entry => Assert.Equal(2, entry.Values["state_version"]));
        Assert.DoesNotContain(logger.Entries, entry => entry.Values["event"] is
            TelemetryEventNames.FieldRelevanceChanged or TelemetryEventNames.FieldGroupRelevanceChanged);

        Assert.Equal(4, DeduplicatedStepCount(logger.Entries));
    }

    [Fact]
    public async Task StateVersion_AdvancesPerStateAdoptionNotPerEmittedLine()
    {
        var logger = new CapturingLogger<EvaluationTelemetryImpl>();
        var telemetry = CreateTelemetry(logger);
        var session = await telemetry.StartSessionAsync("test-app", "form-1", "de", EvaluationChannel.Html, CancellationToken.None);

        telemetry.TrackFieldFocus(session, "field-1");
        telemetry.TrackFieldAttempt(session, "field-1", "keyboard", success: true);

        Assert.Equal(3, logger.Entries.Count);

        // task_start übernimmt keinen Formularzustand und erhöht die Version nicht.
        Assert.Equal(1, logger.Entries[0].Values["state_version"]);
        // Der erste Fokuswechsel verwendet die laufende Zustandsversion.
        Assert.Equal(1, logger.Entries[1].Values["state_version"]);
        // Die folgende Wertänderung übernimmt einen neuen Zustand und erhöht die Version.
        Assert.Equal(2, logger.Entries[2].Values["state_version"]);
    }

    [Fact]
    public async Task RepeatedConfirmedChangesOnTheSameFieldRemainDistinctOccurrences()
    {
        var logger = new CapturingLogger<EvaluationTelemetryImpl>();
        var telemetry = CreateTelemetry(logger);
        var session = await telemetry.StartSessionAsync(
            "test-app",
            "form-1",
            "de",
            EvaluationChannel.Voice,
            CancellationToken.None);

        telemetry.TrackFieldFocus(session, "field-a");
        telemetry.TrackFieldAttempt(session, "field-a", "voice", success: true);
        telemetry.TrackFieldAttempt(session, "field-a", "voice", success: true);
        await telemetry.EndSessionAsync(
            session,
            EvaluationOutcome.Submitted,
            new EvaluationTaskCompletion(1, 1, 0, ParticipantTaskTerminationClassification.Completed, TelemetryMismatchCodes.None),
            CancellationToken.None);

        var stateChanges = logger.Entries
            .Where(entry => entry.Values["event"] is TelemetryEventNames.FocusChange or TelemetryEventNames.ValueChange)
            .ToArray();
        Assert.Equal([1, 2, 3], stateChanges
            .Select(entry => Assert.IsType<int>(entry.Values["state_version"]))
            .ToArray());

        Assert.Equal(3, DeduplicatedStepCount(logger.Entries));
    }
}

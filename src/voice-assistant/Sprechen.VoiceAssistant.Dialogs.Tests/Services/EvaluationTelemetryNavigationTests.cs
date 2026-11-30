using System.Text.Json;
using Sprechen.Mda.Contracts.V1.Telemetry;

using static Sprechen.VoiceAssistant.Dialogs.Tests.Services.EvaluationTelemetryTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Services;

[Collection(EvaluationTelemetryTestCollection.Name)]
public sealed class EvaluationTelemetryNavigationTests
{
    [Fact]
    public async Task TrackNavigationError_WithCrossGroupScope_EmitsNavigationError()
    {
        var (telemetry, session, logger) = await StartCapturedSessionAsync(EvaluationChannel.Voice);

        telemetry.TrackNavigationError(session, NavigationErrorCodes.JumpTargetNotFound, ConstraintScopes.CrossGroup);

        Assert.Equal(2, logger.Entries.Count);
        var data = AssertEventData(logger.Entries[1], "navigation_error");
        Assert.Contains("\"error_code\":\"D-NAVIGATION\"", data, StringComparison.Ordinal);
        Assert.Contains("\"severity\":\"error\"", data, StringComparison.Ordinal);
        Assert.Contains("\"scope\":\"cross_group\"", data, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TrackStatusSnapshot_LogsNavigationChangedAndStatusSnapshot()
    {
        var (telemetry, session, logger) = await StartCapturedSessionAsync(EvaluationChannel.Voice);
        var snapshot = CreateFormStatusSnapshot();

        telemetry.TrackStatusSnapshot(session, snapshot.ToEvaluationStatusSnapshot());

        Assert.Equal(3, logger.Entries.Count);
        Assert.Equal("navigation_changed", logger.Entries[1].Values["event"]);
        Assert.Equal("status_snapshot", logger.Entries[2].Values["event"]);
    }

    [Fact]
    public async Task TrackStatusSnapshot_WhenNavigationIsUnchanged_EmitsOnlyStatusSnapshot()
    {
        var (telemetry, session, logger) = await StartCapturedSessionAsync(EvaluationChannel.Voice);
        var snapshot = CreateFormStatusSnapshot();

        telemetry.TrackStatusSnapshot(session, snapshot.ToEvaluationStatusSnapshot());
        telemetry.TrackStatusSnapshot(session, snapshot.ToEvaluationStatusSnapshot());

        Assert.Equal(4, logger.Entries.Count);
        Assert.Equal("navigation_changed", logger.Entries[1].Values["event"]);
        Assert.Equal("status_snapshot", logger.Entries[2].Values["event"]);
        Assert.Equal("status_snapshot", logger.Entries[3].Values["event"]);
        // Eine wiederholte Meldung desselben Zustands erhöht dessen Version nicht.
        Assert.Equal(1, logger.Entries[3].Values["state_version"]);
    }

    [Fact]
    public async Task NavigationSnapshots_EmitOnlyChangedDimensionsAcrossAFieldReturn()
    {
        var (telemetry, session, logger) = await StartCapturedSessionAsync(EvaluationChannel.Voice);

        telemetry.TrackStatusSnapshot(session, CreateStatusSnapshot("field-a", "group-a"));
        telemetry.TrackStatusSnapshot(session, CreateStatusSnapshot("field-b", "group-a"));
        telemetry.TrackStatusSnapshot(session, CreateStatusSnapshot("field-a", "group-a"));
        await EndSubmittedSessionAsync(telemetry, session);

        var navigation = logger.Entries
            .Where(entry => Equals(entry.Values["event"], TelemetryEventNames.NavigationChanged))
            .ToArray();
        Assert.Equal(3, navigation.Length);
        Assert.Equal([1, 2, 3], navigation.Select(entry => Assert.IsType<int>(entry.Values["state_version"])).ToArray());

        var transitionObjects = navigation.Select(entry =>
        {
            using var data = JsonDocument.Parse(Assert.IsType<string>(entry.Values["data"]));
            return data.RootElement.GetProperty("canonical_transitions")
                .EnumerateArray()
                .Select(transition => transition.GetProperty("object_id").GetString()!)
                .ToArray();
        }).ToArray();
        Assert.Equal(["field-a", "group-a"], transitionObjects[0]);
        Assert.Equal(["field-b"], transitionObjects[1]);
        Assert.Equal(["field-a"], transitionObjects[2]);

        Assert.Equal(4, DeduplicatedStepCount(logger.Entries));
    }

    [Fact]
    public async Task FocusAndFollowingNavigationSnapshotShareOneAdoption()
    {
        var (telemetry, session, logger) = await StartCapturedSessionAsync(EvaluationChannel.Voice);

        telemetry.TrackFieldFocus(session, "field-a");
        telemetry.TrackStatusSnapshot(session, CreateStatusSnapshot("field-a", "group-a"));
        await EndSubmittedSessionAsync(telemetry, session);

        var stateChanges = logger.Entries
            .Where(entry => entry.Values["event"] is TelemetryEventNames.FocusChange or TelemetryEventNames.NavigationChanged)
            .ToArray();
        Assert.Equal(2, stateChanges.Length);
        Assert.All(stateChanges, entry => Assert.Equal(1, entry.Values["state_version"]));
        using var navigationData = JsonDocument.Parse(Assert.IsType<string>(stateChanges[1].Values["data"]));
        Assert.Equal(
            ["group-a"],
            navigationData.RootElement.GetProperty("canonical_transitions")
                .EnumerateArray()
                .Select(transition => transition.GetProperty("object_id").GetString()!)
                .ToArray());
        Assert.Equal(2, DeduplicatedStepCount(logger.Entries));
    }

    [Fact]
    public async Task ASecondFieldTargetInTheSameGroup_RecordsNothingOnItsNavigationSnapshot()
    {
        // Nach dem zweiten Fokuswechsel derselben Feldgruppe sind Feld und Gruppe bereits erfasst.
        // Die folgende Navigationsmeldung ergänzt keinen Übergang und behält dieselbe Version.
        var (telemetry, session, logger) = await StartCapturedSessionAsync(EvaluationChannel.Voice);

        telemetry.TrackFieldFocus(session, "field-a");
        telemetry.TrackStatusSnapshot(session, CreateStatusSnapshot("field-a", "group-a"));
        telemetry.TrackFieldFocus(session, "field-b");
        telemetry.TrackStatusSnapshot(session, CreateStatusSnapshot("field-b", "group-a"));
        await EndSubmittedSessionAsync(telemetry, session);

        var stateChanges = logger.Entries
            .Where(entry => entry.Values["event"] is TelemetryEventNames.FocusChange or TelemetryEventNames.NavigationChanged)
            .ToArray();
        Assert.Equal(4, stateChanges.Length);
        Assert.Equal([1, 1, 2, 2], stateChanges.Select(entry => Assert.IsType<int>(entry.Values["state_version"])).ToArray());
        Assert.Equal(TelemetryEventNames.NavigationChanged, stateChanges[3].Values["event"]);
        using var navigationData = JsonDocument.Parse(Assert.IsType<string>(stateChanges[3].Values["data"]));
        Assert.Equal("field-b", navigationData.RootElement.GetProperty("current_field_id").GetString());
        Assert.Empty(navigationData.RootElement.GetProperty("canonical_transitions").EnumerateArray());
        Assert.Equal(3, DeduplicatedStepCount(logger.Entries));
    }

    private static Task EndSubmittedSessionAsync(IEvaluationTelemetry telemetry, EvaluationSession session)
        => telemetry.EndSessionAsync(
            session,
            EvaluationOutcome.Submitted,
            new EvaluationTaskCompletion(1, 1, 0, ParticipantTaskTerminationClassification.Completed, TelemetryMismatchCodes.None),
            CancellationToken.None);

    private static FormStatusSnapshot CreateFormStatusSnapshot()
        => new(
            Navigation: new FormStatusNavigationPosition(
                CurrentFormId: null,
                CurrentFormIndex: null,
                TotalForms: null,
                CurrentFieldGroupId: "group-1",
                CurrentFieldGroupIndex: 1,
                TotalFieldGroups: 2,
                CurrentFieldId: "field-1"),
            Progress: new FormStatusCompletionProgress(
                AllFields: new FormStatusProgressDimension(2, 4),
                RequiredFieldsOnly: new FormStatusProgressDimension(1, 2),
                FieldGroupBased: new FormStatusProgressDimension(0, 2)),
            CurrentFieldLabel: "Vorname",
            CurrentFieldIndex: 1,
            CurrentFieldGroupTitle: "Persoenliche Daten",
            OpenRequiredFieldCount: 1,
            ValidationErrorCount: 1);

    private static EvaluationFormStatusSnapshot CreateStatusSnapshot(string fieldId, string fieldGroupId)
        => new(
            new EvaluationFormNavigation(fieldId, fieldGroupId, 1, 3),
            new EvaluationFormProgress(
                new EvaluationFormProgressCounter(1, 3),
                new EvaluationFormProgressCounter(1, 2),
                new EvaluationFormProgressCounter(0, 1)),
            OpenRequiredFieldCount: 1,
            ValidationErrorCount: 0);
}

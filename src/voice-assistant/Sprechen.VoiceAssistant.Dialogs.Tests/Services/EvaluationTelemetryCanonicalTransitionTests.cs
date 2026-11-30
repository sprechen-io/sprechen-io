using System.Text.Json;
using Sprechen.Mda.Contracts.V1.Telemetry;

using EvaluationTelemetryImpl = Sprechen.VoiceAssistant.EvaluationTelemetry.EvaluationTelemetry;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Services.EvaluationTelemetryTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Services;

[Collection(EvaluationTelemetryTestCollection.Name)]
public sealed class EvaluationTelemetryCanonicalTransitionTests
{
    [Fact]
    public async Task TrackStateEntry_DoesNotMisclassifyDialogStateAsManualStep()
    {
        var logger = new CapturingLogger<EvaluationTelemetryImpl>();
        var telemetry = CreateTelemetry(logger);
        var session = await telemetry.StartSessionAsync("test-app", "form-1", "de", EvaluationChannel.Voice, CancellationToken.None);

        telemetry.TrackStateEntry(session, "VALIDATING");

        var entry = Assert.Single(logger.Entries);
        Assert.Equal("task_start", entry.Values["event"]);
    }

    [Fact]
    public async Task TransitionAttacher_ManualStepAcceptsOneCompleteModeledTransition()
    {
        var input = ManualStepPayload(
            new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                [TelemetryPayloadProperties.CanonicalClass] = TelemetryCanonicalClasses.FieldCompletionChanged,
                [TelemetryPayloadProperties.TransitionScope] = TelemetryTransitionScopes.Field,
                [TelemetryPayloadProperties.ObjectId] = "field-1",
                [TelemetryPayloadProperties.ResultingState] = TelemetryResultingStates.Complete,
            });

        var result = EvaluationTelemetryTransitionAttacher.Attach(TelemetryEventNames.ManualStep, input);

        var transition = Assert.Single(result.Transitions);
        Assert.Equal(TelemetryCanonicalClasses.FieldCompletionChanged, transition.CanonicalClass);
        Assert.Equal(TelemetryTransitionScopes.Field, transition.Scope);
        Assert.Equal("field-1", transition.ObjectId);
        Assert.Equal(TelemetryResultingStates.Complete, transition.ResultingState);
    }

    [Fact]
    public void TransitionAttacher_ManualStepRejectsMissingOrInvalidTransitions()
    {
        var empty = ManualStepPayload();
        var invalid = ManualStepPayload(
            new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                [TelemetryPayloadProperties.CanonicalClass] = TelemetryCanonicalClasses.FieldTargetChanged,
                [TelemetryPayloadProperties.TransitionScope] = TelemetryTransitionScopes.FieldGroup,
                [TelemetryPayloadProperties.ObjectId] = "group-1",
                [TelemetryPayloadProperties.ResultingState] = TelemetryResultingStates.Targeted,
            });

        Assert.Throws<ArgumentException>(() =>
            EvaluationTelemetryTransitionAttacher.Attach(TelemetryEventNames.ManualStep, empty));
        Assert.Throws<ArgumentException>(() =>
            EvaluationTelemetryTransitionAttacher.Attach(TelemetryEventNames.ManualStep, invalid));
    }

    [Fact]
    public async Task ANavigationWithoutATarget_StaysRecordable_ProjectsNothing_AndStopsClaimingAMeasuredStepCount()
    {
        var logger = new CapturingLogger<EvaluationTelemetryImpl>();
        var telemetry = CreateTelemetry(logger);
        var session = await telemetry.StartSessionAsync(
            "test-app",
            "form-1",
            "de",
            EvaluationChannel.Voice,
            CancellationToken.None);

        // Der übergebene Status enthält weder ein aktuelles Feld noch eine aktuelle Feldgruppe.
        telemetry.TrackStatusSnapshot(session, new FormStatusSnapshot(
            Navigation: new FormStatusNavigationPosition(
                CurrentFormId: null,
                CurrentFormIndex: null,
                TotalForms: null,
                CurrentFieldGroupId: null!,
                CurrentFieldGroupIndex: 1,
                TotalFieldGroups: 1,
                CurrentFieldId: null),
            Progress: new FormStatusCompletionProgress(
                AllFields: new FormStatusProgressDimension(0, 1),
                RequiredFieldsOnly: new FormStatusProgressDimension(0, 1),
                FieldGroupBased: new FormStatusProgressDimension(0, 1)),
            CurrentFieldLabel: null!,
            CurrentFieldIndex: 1,
            CurrentFieldGroupTitle: null!,
            OpenRequiredFieldCount: 1,
            ValidationErrorCount: 0).ToEvaluationStatusSnapshot());

        await telemetry.EndSessionAsync(
            session,
            EvaluationOutcome.Submitted,
            new EvaluationTaskCompletion(1, 1, 0, ParticipantTaskTerminationClassification.Completed, TelemetryMismatchCodes.None),
            CancellationToken.None);

        var navigation = logger.Entries.Single(entry => Equals(entry.Values["event"], TelemetryEventNames.NavigationChanged));
        using var navigationData = JsonDocument.Parse(Assert.IsType<string>(navigation.Values["data"]));

        // Fehlende Navigationsziele werden durch die vorgesehenen Platzhalter dargestellt.
        Assert.Equal("n/a", navigationData.RootElement.GetProperty("current_field_id").GetString());
        Assert.Equal("n/a", navigationData.RootElement.GetProperty("current_field_group_id").GetString());

        // Die Platzhalter selbst ergeben keinen Zustandsübergang.
        Assert.Empty(navigationData.RootElement.GetProperty("canonical_transitions").EnumerateArray());

        // Die Meldung bleibt als schrittfähiges Ereignis ohne projizierten Übergang erkennbar.
        // Aus ihrer leeren Liste wird kein Schritt gezählt.
        Assert.True(IsStepCapableWithoutProjection(navigation));
        Assert.Equal(0, DeduplicatedStepCount(logger.Entries));
    }

    [Fact]
    public async Task ARunInWhichEveryStepCapableLineProjects_LeavesNoUnprojectedStepCapableLine()
    {
        // Dieser Lauf enthält einen tatsächlichen Fokusübergang und keine fehlende Projektion.
        var logger = new CapturingLogger<EvaluationTelemetryImpl>();
        var telemetry = CreateTelemetry(logger);
        var session = await telemetry.StartSessionAsync(
            "test-app",
            "form-1",
            "de",
            EvaluationChannel.Voice,
            CancellationToken.None);

        telemetry.TrackFieldFocus(session, "field-1");
        await telemetry.EndSessionAsync(
            session,
            EvaluationOutcome.Submitted,
            new EvaluationTaskCompletion(1, 1, 0, ParticipantTaskTerminationClassification.Completed, TelemetryMismatchCodes.None),
            CancellationToken.None);

        Assert.DoesNotContain(logger.Entries, IsStepCapableWithoutProjection);
        Assert.Equal(1, DeduplicatedStepCount(logger.Entries));
    }

    private static Dictionary<string, object?> ManualStepPayload(
        params IReadOnlyDictionary<string, object?>[] transitions)
    {
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            [TelemetryPayloadProperties.CanonicalTransitions] = transitions.Cast<object?>().ToArray(),
        };
    }

    private static bool IsStepCapableWithoutProjection(CapturingLogEntry entry)
    {
        using var document = JsonDocument.Parse(Assert.IsType<string>(entry.Values["data"]));
        var payload = document.RootElement.EnumerateObject().ToDictionary(
            static property => property.Name,
            static property => (object?)(property.Value.ValueKind switch
            {
                JsonValueKind.String => property.Value.GetString(),
                JsonValueKind.True => true,
                JsonValueKind.False => false,
                JsonValueKind.Number => property.Value.GetInt32(),
                _ => null,
            }),
            StringComparer.Ordinal);
        return TelemetryCanonicalTransitionProjection.IsProjectionMissing(
            Assert.IsType<string>(entry.Values["event"]),
            payload);
    }
}

using Sprechen.Mda.Contracts.V1.FormSurfaces;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(SpeechAssistantReducerTests))]
public sealed class SpeechAssistantReducerSilentInputSubmissionTests
{
    [Fact]
    public void Reduce_WhenSilentInputSubmitMatches_EntersPendingAndQueuesTransaction()
    {
        var reducer = new SpeechAssistantReducer();
        var identity = new SpeechAssistantSilentInputSnapshotIdentity(
            "corr",
            "run",
            2,
            "app",
            "form",
            "nameField");
        var editing = SpeechAssistantState.Initial with
        {
            Phase = SpeechAssistantPhase.Paused,
            CorrelationId = "corr",
            SelectedIsoCode = "de",
            SelectedApplicationId = "app",
            SelectedFormId = "form",
            SessionId = "run",
            SurfaceRevision = 2,
            SilentInput = new SpeechAssistantFormSurfaceInteractionState(
                SpeechAssistantSilentInputPhase.Editing,
                "nameField",
                SpeechAssistantSilentInputControlKind.Text,
                OriginSurfaceRevision: 0,
                RepairKind: null)
        };

        var update = reducer.Reduce(
            editing,
            new SpeechAssistantSilentInputSubmitRequestedEvent(identity, "Ada"));

        Assert.Equal(SpeechAssistantSilentInputPhase.Pending, update.State.SilentInput!.Phase);
        Assert.False(string.IsNullOrWhiteSpace(update.State.SilentInputOperationId));
        Assert.Equal(2, update.Effects.Count);
        Assert.IsType<PublishSilentInputSurfaceEffect>(update.Effects[0]);
        Assert.IsType<ExecuteFormSilentInputTransactionEffect>(update.Effects[1]);
    }

    [Fact]
    public void Reduce_WhenSilentInputSubmitIsStale_LeavesStateUnchanged()
    {
        var reducer = new SpeechAssistantReducer();
        var editing = SpeechAssistantState.Initial with
        {
            Phase = SpeechAssistantPhase.Paused,
            CorrelationId = "corr",
            SelectedIsoCode = "de",
            SelectedApplicationId = "app",
            SelectedFormId = "form",
            SessionId = "run",
            SurfaceRevision = 2,
            SilentInput = new SpeechAssistantFormSurfaceInteractionState(
                SpeechAssistantSilentInputPhase.Editing,
                "nameField",
                SpeechAssistantSilentInputControlKind.Text,
                OriginSurfaceRevision: 0,
                RepairKind: null)
        };

        var update = reducer.Reduce(
            editing,
            new SpeechAssistantSilentInputSubmitRequestedEvent(
                new SpeechAssistantSilentInputSnapshotIdentity(
                    "corr",
                    "run",
                    1,
                    "app",
                    "form",
                    "nameField"),
                "Ada"));

        Assert.Same(editing, update.State);
        Assert.Empty(update.Effects);
    }

    [Fact]
    public void Reduce_WhenSilentInputApplied_DispatchesAcceptedEvent()
    {
        var reducer = new SpeechAssistantReducer();
        var snapshot = new FormSurfaceSnapshot();
        var pending = SpeechAssistantState.Initial with
        {
            Phase = SpeechAssistantPhase.Paused,
            CorrelationId = "corr",
            SelectedIsoCode = "de",
            SelectedApplicationId = "app",
            SelectedFormId = "form",
            SessionId = "run",
            SurfaceRevision = 3,
            SilentInputOperationId = "op",
            SilentInputPendingIntent = FormSilentInputIntentKind.Replace,
            SilentInput = new SpeechAssistantFormSurfaceInteractionState(
                SpeechAssistantSilentInputPhase.Pending,
                "nameField",
                SpeechAssistantSilentInputControlKind.Text,
                OriginSurfaceRevision: 1,
                RepairKind: null)
        };

        var update = reducer.Reduce(
            pending,
            new SpeechAssistantSilentInputTransactionCompletedEvent(
                "op",
                FormSilentInputTransactionResult.Applied(
                    SpeechAssistantApplicationSessionState.Empty,
                    canonicalSame: false,
                    snapshot,
                    new FormSilentInputEligibilityProjection(
                        "nameField",
                        SpeechAssistantSilentInputControlKind.Text))));

        Assert.Equal(SpeechAssistantSilentInputPhase.Available, update.State.SilentInput!.Phase);
        Assert.Equal(2, update.Effects.Count);
        var accepted = Assert.IsType<DispatchSilentInputAcceptedEffect>(update.Effects[1]);
        Assert.Equal(FormSilentInputAcceptedIntentKind.Replace, accepted.Accepted.IntentKind);
        Assert.Equal("op", accepted.Accepted.OperationId);
        Assert.Equal(1, accepted.Accepted.OriginSurfaceRevision);
        Assert.Equal(4, accepted.Accepted.PublishedSurfaceRevision);
    }
}

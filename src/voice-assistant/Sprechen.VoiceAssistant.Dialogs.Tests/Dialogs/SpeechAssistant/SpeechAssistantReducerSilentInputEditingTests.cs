namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(SpeechAssistantReducerTests))]
public sealed class SpeechAssistantReducerSilentInputEditingTests
{
    [Fact]
    public void Reduce_WhenSilentInputRequestedWhilePaused_EntersTransitioningWithoutLeavingPause()
    {
        var reducer = new SpeechAssistantReducer();
        var snapshot = SpeechAssistantPauseSnapshot.Capture(SpeechAssistantState.Initial with
        {
            Phase = SpeechAssistantPhase.Engaged,
            ActiveDialog = SpeechAssistantDialogKind.VoiceCommand,
            CorrelationId = "corr",
            SelectedIsoCode = "de",
            SelectedApplicationId = "app",
            SelectedFormId = "form"
        });
        var paused = SpeechAssistantState.Initial with
        {
            Phase = SpeechAssistantPhase.Paused,
            ActiveDialog = SpeechAssistantDialogKind.VoiceCommand,
            SelectedIsoCode = "de",
            SelectedApplicationId = "app",
            SelectedFormId = "form",
            CorrelationId = "corr",
            PauseSnapshot = snapshot
        };

        var update = reducer.Reduce(
            paused,
            new SpeechAssistantVoiceCommandPausedEvent(
                VoiceCommandDialogResult.SilentInputRequested(
                    new FormSilentInputEligibilityProjection(
                        "nameField",
                        SpeechAssistantSilentInputControlKind.Text))));

        Assert.Equal(SpeechAssistantPhase.Paused, update.State.Phase);
        Assert.Equal(1, update.State.SurfaceRevision);
        Assert.NotNull(update.State.SilentInput);
        Assert.Equal(SpeechAssistantSilentInputPhase.Transitioning, update.State.SilentInput.Phase);
        Assert.Equal("nameField", update.State.SilentInput.FieldId);
        Assert.Equal(SpeechAssistantSilentInputControlKind.Text, update.State.SilentInput.ControlKind);
        Assert.Equal(0, update.State.SilentInput.OriginSurfaceRevision);
        Assert.Equal(2, update.Effects.Count);
        Assert.IsType<PublishSilentInputSurfaceEffect>(update.Effects[0]);
        Assert.IsType<SpeakSilentInputReadyEffect>(update.Effects[1]);
    }

    [Fact]
    public void Reduce_WhenSilentInputReadyPlaybackMatches_EntersEditing()
    {
        var reducer = new SpeechAssistantReducer();
        var transitioning = SpeechAssistantState.Initial with
        {
            Phase = SpeechAssistantPhase.Paused,
            SurfaceRevision = 1,
            SilentInput = new SpeechAssistantFormSurfaceInteractionState(
                SpeechAssistantSilentInputPhase.Transitioning,
                "nameField",
                SpeechAssistantSilentInputControlKind.Text,
                OriginSurfaceRevision: 0,
                RepairKind: null)
        };

        var update = reducer.Reduce(
            transitioning,
            new SpeechAssistantSilentInputReadySpokenEvent(1));

        Assert.Equal(SpeechAssistantSilentInputPhase.Editing, update.State.SilentInput!.Phase);
        Assert.Equal(2, update.State.SurfaceRevision);
        Assert.Single(update.Effects);
        Assert.IsType<PublishSilentInputSurfaceEffect>(update.Effects[0]);
    }

    [Fact]
    public void Reduce_WhenSilentInputReadyPlaybackIsStale_LeavesStateUnchanged()
    {
        var reducer = new SpeechAssistantReducer();
        var transitioning = SpeechAssistantState.Initial with
        {
            Phase = SpeechAssistantPhase.Paused,
            SurfaceRevision = 1,
            SilentInput = new SpeechAssistantFormSurfaceInteractionState(
                SpeechAssistantSilentInputPhase.Transitioning,
                "nameField",
                SpeechAssistantSilentInputControlKind.Text,
                OriginSurfaceRevision: 0,
                RepairKind: null)
        };

        var update = reducer.Reduce(
            transitioning,
            new SpeechAssistantSilentInputReadySpokenEvent(0));

        Assert.Same(transitioning, update.State);
    }

    [Fact]
    public void Reduce_WhenSilentInputReadyPlaybackFails_ReturnsToAvailable()
    {
        var reducer = new SpeechAssistantReducer();
        var transitioning = SpeechAssistantState.Initial with
        {
            Phase = SpeechAssistantPhase.Paused,
            SelectedIsoCode = "de",
            SurfaceRevision = 1,
            SilentInput = new SpeechAssistantFormSurfaceInteractionState(
                SpeechAssistantSilentInputPhase.Transitioning,
                "nameField",
                SpeechAssistantSilentInputControlKind.Text,
                OriginSurfaceRevision: 0,
                RepairKind: null)
        };

        var update = reducer.Reduce(
            transitioning,
            new SpeechAssistantSilentInputReadyPlaybackFailedEvent(1));

        Assert.Equal(SpeechAssistantSilentInputPhase.Available, update.State.SilentInput!.Phase);
        Assert.Equal(2, update.State.SurfaceRevision);
    }
}

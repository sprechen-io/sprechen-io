namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(SpeechAssistantReducerTests))]
public sealed class SpeechAssistantReducerWakeWordTests
{
    [Fact]
    public void Reduce_WhenArmedAndWakeWordDetectedWithoutCommand_OpensFormsCatalogAnnouncement()
    {
        var reducer = new SpeechAssistantReducer();
        var state = SpeechAssistantState.Initial with { Phase = SpeechAssistantPhase.Armed, SelectedIsoCode = "de" };

        var update = reducer.Reduce(state, new SpeechAssistantWakeWordDetectedEvent("Okay"));

        // Ohne Anfangstranskript startet die Katalogankündigung. Ein zusätzlicher
        // Effekt für die Aufnahmebereitschaft darf ihr hier nicht vorausgehen.
        Assert.Equal(SpeechAssistantPhase.Engaged, update.State.Phase);
        Assert.Equal(SpeechAssistantDialogKind.FormsCatalog, update.State.ActiveDialog);
        var dialogEffect = Assert.IsType<RunFormsCatalogDialogEffect>(Assert.Single(update.Effects));
        Assert.False(dialogEffect.HasInitialTranscript);
    }

    [Fact]
    public void Reduce_WhenArmedAndWakeWordDetectedWithCommand_StartsFormsCatalogDialog()
    {
        var reducer = new SpeechAssistantReducer();
        var state = SpeechAssistantState.Initial with { Phase = SpeechAssistantPhase.Armed, SelectedIsoCode = "de" };

        var update = reducer.Reduce(state, new SpeechAssistantWakeWordDetectedEvent("Okay Alpha", "Alpha"));

        Assert.Equal(SpeechAssistantPhase.Engaged, update.State.Phase);
        Assert.Equal(SpeechAssistantDialogKind.FormsCatalog, update.State.ActiveDialog);
        Assert.Collection(
            update.Effects,
            effect => Assert.IsType<RunFormsCatalogDialogEffect>(effect));
    }

    [Fact]
    public void Reduce_WhenArmedAndAcousticWakeWordDetected_OpensFormsCatalogAnnouncement()
    {
        var reducer = new SpeechAssistantReducer();
        var state = SpeechAssistantState.Initial with { Phase = SpeechAssistantPhase.Armed, SelectedIsoCode = "de" };
        var wakeEvent = SpeechAssistantWakeWordDetectedEvent.FromAcousticEvidence(
            new AcousticWakeWordEvidence("acoustic.okay", 0.91d, new SampleCursor(42)),
            correlationId: "corr");

        var update = reducer.Reduce(state, wakeEvent);

        // Auch akustische Aktivierung liefert kein Anfangstranskript und startet denselben Ankündigungspfad.
        Assert.Equal(SpeechAssistantPhase.Engaged, update.State.Phase);
        Assert.Equal(SpeechAssistantDialogKind.FormsCatalog, update.State.ActiveDialog);
        var dialogEffect = Assert.IsType<RunFormsCatalogDialogEffect>(Assert.Single(update.Effects));
        Assert.False(dialogEffect.HasInitialTranscript);
    }

    public static TheoryData<SpeechAssistantEvent> LateWakeRuntimeEvents() => new()
    {
        new SpeechAssistantWakeWordDetectedEvent("Okay"),
        new SpeechAssistantWakeWordMissedEvent(nameof(WakeWordActivationStatus.MissingLeadingWakeWord), 38, "corr"),
        new SpeechAssistantWakeWordRecognitionFailedEvent("queue-full"),
        new SpeechAssistantWakeWordListenerFailedEvent()
    };

    [Theory]
    [MemberData(nameof(LateWakeRuntimeEvents))]
    public void Reduce_WhenCompletedAndLateWakeRuntimeEvent_ReducesAsNoOp(SpeechAssistantEvent wakeEvent)
    {
        var reducer = new SpeechAssistantReducer();
        var state = SpeechAssistantState.Initial with { Phase = SpeechAssistantPhase.Completed, SelectedIsoCode = "de" };

        var update = reducer.Reduce(state, wakeEvent);

        Assert.Same(state, update.State);
        Assert.Empty(update.Effects);
    }

    [Theory]
    [MemberData(nameof(LateWakeRuntimeEvents))]
    public void Reduce_WhenPausedAndLateWakeRuntimeEvent_ReducesAsNoOp(SpeechAssistantEvent wakeEvent)
    {
        var reducer = new SpeechAssistantReducer();
        var state = SpeechAssistantState.Initial with { Phase = SpeechAssistantPhase.Paused, SelectedIsoCode = "de" };

        var update = reducer.Reduce(state, wakeEvent);

        Assert.Same(state, update.State);
        Assert.Empty(update.Effects);
    }

    [Fact]
    public void Reduce_WhenArmedAndWakeWordListenerFailed_CompletesAndQueuesReturnToArmed()
    {
        var reducer = new SpeechAssistantReducer();
        var state = SpeechAssistantState.Initial with { Phase = SpeechAssistantPhase.Armed, SelectedIsoCode = "de" };

        var update = reducer.Reduce(state, new SpeechAssistantWakeWordListenerFailedEvent());

        Assert.Equal(SpeechAssistantPhase.Completed, update.State.Phase);
        Assert.Null(update.State.ActiveDialog);
        Assert.Equal("de", update.State.SelectedIsoCode);
        Assert.Collection(
            update.Effects,
            effect => Assert.IsType<DispatchSpeechAssistantEventEffect>(effect));
    }

    [Fact]
    public void Reduce_WhenArmedAndWakeWordMissed_KeepsStateAndProducesNoEffect()
    {
        var reducer = new SpeechAssistantReducer();
        var state = SpeechAssistantState.Initial with { Phase = SpeechAssistantPhase.Armed, SelectedIsoCode = "de" };

        var update = reducer.Reduce(
            state,
            new SpeechAssistantWakeWordMissedEvent(
                status: nameof(WakeWordActivationStatus.MissingLeadingWakeWord),
                confidencePercent: 38,
                correlationId: "abc"));

        Assert.Equal(SpeechAssistantPhase.Armed, update.State.Phase);
        Assert.Equal("de", update.State.SelectedIsoCode);
        Assert.Empty(update.Effects);
    }
}

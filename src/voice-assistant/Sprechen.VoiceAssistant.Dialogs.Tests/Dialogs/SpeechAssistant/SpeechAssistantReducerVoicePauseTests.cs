using System.Collections.Immutable;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(SpeechAssistantReducerTests))]
public sealed class SpeechAssistantReducerVoicePauseTests
{
    [Fact]
    public void Reduce_WhenArmedAndVoiceInputPaused_CapturesPauseSnapshotWithoutEffects()
    {
        var reducer = new SpeechAssistantReducer();
        var state = SpeechAssistantState.Initial with { Phase = SpeechAssistantPhase.Armed, SelectedIsoCode = "de" };

        var update = reducer.Reduce(state, new SpeechAssistantVoiceInputPausedEvent());

        Assert.Equal(SpeechAssistantPhase.Paused, update.State.Phase);
        Assert.Null(update.State.ActiveDialog);
        Assert.Empty(update.Effects);
        var snapshot = Assert.IsType<SpeechAssistantPauseSnapshot>(update.State.PauseSnapshot);
        Assert.Equal(SpeechAssistantPhase.Armed, snapshot.Phase);
        Assert.Equal("de", snapshot.SelectedIsoCode);
    }

    [Fact]
    public void Reduce_WhenPausedAndVoiceInputResumedFromArmed_RestoresWakeListening()
    {
        var reducer = new SpeechAssistantReducer();
        var paused = SpeechAssistantState.Initial with
        {
            Phase = SpeechAssistantPhase.Paused,
            SelectedIsoCode = "de",
            PauseSnapshot = new SpeechAssistantPauseSnapshot(
                SpeechAssistantPhase.Armed,
                null,
                null,
                "de",
                null,
                null)
        };

        var update = reducer.Reduce(paused, new SpeechAssistantVoiceInputResumedEvent());

        Assert.Equal(SpeechAssistantPhase.Armed, update.State.Phase);
        Assert.Null(update.State.PauseSnapshot);
        Assert.Collection(
            update.Effects,
            effect => Assert.IsType<PlayArmedListeningCueEffect>(effect),
            effect => Assert.IsType<ListenForWakeWordEffect>(effect));
    }

    [Fact]
    public void Reduce_WhenPausedAndVoiceInputResumedFromVoiceCommand_RestoresVoiceCommandDialog()
    {
        var reducer = new SpeechAssistantReducer();
        var paused = SpeechAssistantState.Initial with
        {
            Phase = SpeechAssistantPhase.Paused,
            ActiveDialog = SpeechAssistantDialogKind.VoiceCommand,
            SelectedIsoCode = "de",
            SelectedApplicationId = "app",
            SelectedFormId = "form",
            CorrelationId = "corr",
            PauseSnapshot = new SpeechAssistantPauseSnapshot(
                SpeechAssistantPhase.Engaged,
                SpeechAssistantDialogKind.VoiceCommand,
                "corr",
                "de",
                "app",
                "form")
        };

        var update = reducer.Reduce(paused, new SpeechAssistantVoiceInputResumedEvent());

        Assert.Equal(SpeechAssistantPhase.Engaged, update.State.Phase);
        Assert.Equal(SpeechAssistantDialogKind.VoiceCommand, update.State.ActiveDialog);
        Assert.Null(update.State.PauseSnapshot);
        Assert.Collection(update.Effects, effect => Assert.IsType<RunVoiceCommandDialogEffect>(effect));
    }

    [Fact]
    public void Reduce_WhenPausedAndVoiceCommandPaused_MergesDictatedValuesAndKeepsPausedState()
    {
        var reducer = new SpeechAssistantReducer();
        var snapshot = new SpeechAssistantPauseSnapshot(
            SpeechAssistantPhase.Engaged,
            SpeechAssistantDialogKind.VoiceCommand,
            "corr",
            "de",
            "app",
            "form");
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
                VoiceCommandDialogResult.Paused(
                    "app",
                    "form",
                    ImmutableDictionary.CreateRange(
                        StringComparer.OrdinalIgnoreCase,
                        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["firstName"] = "Max" }))));

        // Die neuen Werte werden im pausierten Zustand übernommen.
        // Der gespeicherte Fortsetzungszustand bleibt für den späteren Neustart erhalten.
        Assert.Equal(SpeechAssistantPhase.Paused, update.State.Phase);
        Assert.Equal(SpeechAssistantDialogKind.VoiceCommand, update.State.ActiveDialog);
        Assert.Empty(update.Effects);
        Assert.Equal(snapshot, update.State.PauseSnapshot);

        var formSession = update.State.ApplicationSessions["app"].FormsById["form"];
        Assert.Equal("Max", formSession.ValuesByVariableId["firstName"]);
        Assert.False(formSession.IsSubmitted);
    }

    [Fact]
    public void Reduce_WhenVoiceCommandPausedOutsidePausedPhase_ReducesAsNoOpWithoutMergeOrFault()
    {
        var reducer = new SpeechAssistantReducer();
        var engaged = SpeechAssistantState.Initial with
        {
            Phase = SpeechAssistantPhase.Engaged,
            ActiveDialog = SpeechAssistantDialogKind.VoiceCommand,
            SelectedIsoCode = "de",
            SelectedApplicationId = "app",
            SelectedFormId = "form"
        };

        var update = reducer.Reduce(
            engaged,
            new SpeechAssistantVoiceCommandPausedEvent(
                VoiceCommandDialogResult.Paused(
                    "app",
                    "form",
                    ImmutableDictionary.CreateRange(
                        StringComparer.OrdinalIgnoreCase,
                        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["firstName"] = "Max" }))));

        // Nach Verlassen der Pause darf ein verspätetes Werteereignis
        // weder Werte übernehmen noch neue Effekte auslösen.
        Assert.Same(engaged, update.State);
        Assert.Empty(update.Effects);
        Assert.False(update.State.ApplicationSessions.ContainsKey("app"));
    }

    [Fact]
    public void Reduce_WhenIdleAndVoiceInputPaused_ReducesAsNoOp()
    {
        var reducer = new SpeechAssistantReducer();
        var state = SpeechAssistantState.Initial;

        var update = reducer.Reduce(state, new SpeechAssistantVoiceInputPausedEvent());

        Assert.Same(state, update.State);
        Assert.Empty(update.Effects);
    }

    [Fact]
    public void Reduce_WhenCompletedAndVoiceInputPaused_ReducesAsNoOp()
    {
        var reducer = new SpeechAssistantReducer();
        var state = SpeechAssistantState.Initial with { Phase = SpeechAssistantPhase.Completed, SelectedIsoCode = "de" };

        var update = reducer.Reduce(state, new SpeechAssistantVoiceInputPausedEvent());

        Assert.Same(state, update.State);
        Assert.Empty(update.Effects);
    }

    [Fact]
    public void Reduce_WhenPausedAndVoiceInputPaused_ReducesAsNoOp()
    {
        var reducer = new SpeechAssistantReducer();
        var state = SpeechAssistantState.Initial with { Phase = SpeechAssistantPhase.Paused, SelectedIsoCode = "de" };

        var update = reducer.Reduce(state, new SpeechAssistantVoiceInputPausedEvent());

        Assert.Same(state, update.State);
        Assert.Empty(update.Effects);
    }
}

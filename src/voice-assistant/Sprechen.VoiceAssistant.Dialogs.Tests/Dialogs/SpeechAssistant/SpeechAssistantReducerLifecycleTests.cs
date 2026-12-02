using System.Collections.Immutable;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(SpeechAssistantReducerTests))]
public sealed class SpeechAssistantReducerLifecycleTests
{
    [Fact]
    public void Reduce_WhenIdleAndPressed_QueuesReturnToArmedWithModeledDefaultLanguage()
    {
        var reducer = new SpeechAssistantReducer();

        var update = reducer.Reduce(SpeechAssistantState.Initial, new SpeechAssistantPressedEvent());

        SpeechAssistantReducerAssertions.CompletedWithSingleDispatch(update);
        Assert.Equal(VoiceInterfaceModelCatalog.DefaultLanguage, update.State.SelectedIsoCode);
    }

    [Fact]
    public void Reduce_WhenIdleAndLanguageSelected_QueuesReturnToArmed()
    {
        var reducer = new SpeechAssistantReducer();

        var update = reducer.Reduce(SpeechAssistantState.Initial, new SpeechAssistantLanguageSelectedEvent("de-DE"));

        SpeechAssistantReducerAssertions.CompletedWithSingleDispatch(update);
        Assert.Equal("de", update.State.SelectedIsoCode);
    }

    [Fact]
    public void Reduce_WhenCompletedAndReturnToArmed_PlaysListeningCueBeforeWakeWordListening()
    {
        var reducer = new SpeechAssistantReducer();
        var state = SpeechAssistantReducerTestState.InPhase(SpeechAssistantPhase.Completed, "de");

        var update = reducer.Reduce(state, new SpeechAssistantReturnToArmedEvent());

        Assert.Equal(SpeechAssistantPhase.Armed, update.State.Phase);
        Assert.Null(update.State.ActiveDialog);
        Assert.Collection(
            update.Effects,
            effect => Assert.IsType<PlayArmedListeningCueEffect>(effect),
            effect => Assert.IsType<ListenForWakeWordEffect>(effect));
    }

    [Fact]
    public void Reduce_WhenCompletedAndLanguageSelected_InterruptsReturnToArmed()
    {
        var reducer = new SpeechAssistantReducer();
        var state = SpeechAssistantReducerTestState.InPhase(SpeechAssistantPhase.Completed, "en");

        var update = reducer.Reduce(state, new SpeechAssistantLanguageSelectedEvent("de-DE"));

        SpeechAssistantReducerAssertions.CompletedWithSingleDispatch(update);
        Assert.Equal("de", update.State.SelectedIsoCode);
    }

    [Fact]
    public void Reduce_WhenArmedAndLanguageSelected_CompletesAndQueuesReturnToArmed()
    {
        var reducer = new SpeechAssistantReducer();
        var state = SpeechAssistantReducerTestState.Armed("en");

        var update = reducer.Reduce(state, new SpeechAssistantLanguageSelectedEvent("de-DE"));

        SpeechAssistantReducerAssertions.CompletedWithSingleDispatch(update);
        Assert.Equal("de", update.State.SelectedIsoCode);
    }

    [Fact]
    public void Reduce_WhenVoiceCommandCompleted_CompletesAndQueuesReturnToArmed()
    {
        var reducer = new SpeechAssistantReducer();
        var state = SpeechAssistantReducerTestState.InPhase(SpeechAssistantPhase.Engaged, "de") with
        {
            ActiveDialog = SpeechAssistantDialogKind.VoiceCommand
        };

        var update = reducer.Reduce(
            state,
            new SpeechAssistantVoiceCommandCompletedEvent(
                VoiceCommandLifecycleResults.Submitted(
                    "test-app",
                    "test-form",
                    ImmutableDictionary.CreateRange(
                        StringComparer.OrdinalIgnoreCase,
                        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["firstName"] = "Max" }))));

        SpeechAssistantReducerAssertions.CompletedWithSingleDispatch(update);

        Assert.True(update.State.ApplicationSessions.ContainsKey("test-app"));
        var appSession = update.State.ApplicationSessions["test-app"];
        Assert.True(appSession.FormsById.ContainsKey("test-form"));
        Assert.True(appSession.FormsById["test-form"].IsSubmitted);
        Assert.Equal("Max", appSession.FormsById["test-form"].ValuesByVariableId["firstName"]);
    }

    [Fact]
    public void Reduce_WhenArmedAndPressed_CompletesAndQueuesReturnToArmed()
    {
        var reducer = new SpeechAssistantReducer();
        var state = SpeechAssistantReducerTestState.Armed("de");

        var update = reducer.Reduce(state, new SpeechAssistantPressedEvent());

        SpeechAssistantReducerAssertions.CompletedWithSingleDispatch(update);
        Assert.Equal("de", update.State.SelectedIsoCode);
    }

    [Fact]
    public void Reduce_WhenPausedAndStartupLanguageSelected_ReducesAsNoOp()
    {
        var reducer = new SpeechAssistantReducer();
        var state = SpeechAssistantReducerTestState.InPhase(SpeechAssistantPhase.Paused, "de");

        var update = reducer.Reduce(state, new SpeechAssistantLanguageSelectedEvent("en"));

        Assert.Same(state, update.State);
        Assert.Empty(update.Effects);
    }

    [Theory]
    [InlineData(SpeechAssistantDialogKind.VoiceCommand)]
    [InlineData(SpeechAssistantDialogKind.FormsCatalog)]
    [InlineData(SpeechAssistantDialogKind.FormSelection)]
    public void Reduce_WhenEngagedAndStartupLanguageSelected_ReducesAsNoOp(SpeechAssistantDialogKind dialog)
    {
        var reducer = new SpeechAssistantReducer();
        var state = SpeechAssistantReducerTestState.EngagedWithSelectedForm(dialog) with { SelectedIsoCode = "de" };

        var update = reducer.Reduce(state, new SpeechAssistantLanguageSelectedEvent("en"));

        Assert.Same(state, update.State);
        Assert.Empty(update.Effects);
    }
}

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(SpeechAssistantReducerTests))]
public sealed class SpeechAssistantReducerApplicationSelectionTests
{
    [Fact]
    public void Reduce_WhenApplicationSelectedWithMultipleForms_ResetsSelectedFormBeforeFormSelection()
    {
        var reducer = new SpeechAssistantReducer();
        var state = SpeechAssistantState.Initial with
        {
            Phase = SpeechAssistantPhase.Engaged,
            ActiveDialog = SpeechAssistantDialogKind.FormsCatalog,
            SelectedIsoCode = "de",
            SelectedApplicationId = "old-app",
            SelectedFormId = "old-form"
        };

        var update = reducer.Reduce(state, new SpeechAssistantApplicationSelectedEvent("new-app", "New App", 2, default, "en"));

        Assert.Equal(SpeechAssistantPhase.Engaged, update.State.Phase);
        Assert.Equal(SpeechAssistantDialogKind.FormSelection, update.State.ActiveDialog);
        Assert.Equal("en", update.State.SelectedIsoCode);
        Assert.Equal("new-app", update.State.SelectedApplicationId);
        Assert.Null(update.State.SelectedFormId);
        Assert.Collection(
            update.Effects,
            effect => Assert.IsType<RunFormSelectionDialogEffect>(effect));
    }

    [Fact]
    public void Reduce_WhenApplicationSelectionCancelledAfterLanguageChange_PreservesNewIsoCodeBeforeRearm()
    {
        var reducer = new SpeechAssistantReducer();
        var state = SpeechAssistantState.Initial with
        {
            Phase = SpeechAssistantPhase.Engaged,
            ActiveDialog = SpeechAssistantDialogKind.FormsCatalog,
            SelectedIsoCode = "de"
        };

        var update = reducer.Reduce(state, new SpeechAssistantApplicationSelectionCancelledEvent("en"));

        Assert.Equal(SpeechAssistantPhase.Completed, update.State.Phase);
        Assert.Null(update.State.ActiveDialog);
        Assert.Equal("en", update.State.SelectedIsoCode);
        Assert.Collection(
            update.Effects,
            effect => Assert.IsType<DispatchSpeechAssistantEventEffect>(effect));
    }
}

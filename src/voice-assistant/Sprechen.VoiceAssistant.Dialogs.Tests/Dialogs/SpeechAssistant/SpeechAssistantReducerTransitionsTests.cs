namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

public sealed class SpeechAssistantReducerTransitionsTests
{
    [Fact]
    public void CompleteAndQueueReturnToArmedWithResolvedLanguage_NormalizesLanguageAndQueuesReturn()
    {
        var state = SpeechAssistantReducerTestState.Armed("en-US") with
        {
            ActiveDialog = SpeechAssistantDialogKind.FormsCatalog
        };

        var update = SpeechAssistantReducerTransitions.CompleteAndQueueReturnToArmedWithResolvedLanguage(state);

        SpeechAssistantReducerAssertions.CompletedWithSingleDispatch(update);
        Assert.Equal("en", update.State.SelectedIsoCode);
    }

    [Fact]
    public void CompleteAndQueueReturnToArmedWithoutSelection_ClearsSelectionAndQueuesReturn()
    {
        var state = SpeechAssistantReducerTestState.EngagedWithSelectedForm(SpeechAssistantDialogKind.VoiceCommand);

        var update = SpeechAssistantReducerTransitions.CompleteAndQueueReturnToArmedWithoutSelection(state);

        SpeechAssistantReducerAssertions.CompletedWithSingleDispatch(update);
        Assert.Null(update.State.SelectedApplicationId);
        Assert.Null(update.State.SelectedFormId);
    }

    [Fact]
    public void UnsupportedEvent_WhenDialogIsProvided_NamesPhaseAndDialog()
    {
        var exception = Assert.Throws<InvalidOperationException>(
            () => SpeechAssistantReducerTransitions.UnsupportedEvent(
                new SpeechAssistantPressedEvent(),
                SpeechAssistantPhase.Engaged,
                SpeechAssistantDialogKind.VoiceCommand));

        Assert.Contains("Unsupported speech assistant event", exception.Message, StringComparison.Ordinal);
        Assert.Contains("SpeechAssistantPressedEvent", exception.Message, StringComparison.Ordinal);
        Assert.Contains("Engaged", exception.Message, StringComparison.Ordinal);
        Assert.Contains("VoiceCommand", exception.Message, StringComparison.Ordinal);
    }
}

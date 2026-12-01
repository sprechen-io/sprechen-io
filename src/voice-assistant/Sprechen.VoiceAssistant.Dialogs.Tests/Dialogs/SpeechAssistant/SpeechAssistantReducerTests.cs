namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(SpeechAssistantReducerTests))]
public sealed class SpeechAssistantReducerTests
{
    [Fact]
    public void Reduce_WhenIdleAndUnsupportedEvent_ThrowsInvalidOperationException()
    {
        var reducer = new SpeechAssistantReducer();
        var state = SpeechAssistantState.Initial;

        var exception = Assert.Throws<InvalidOperationException>(() => reducer.Reduce(state, new SpeechAssistantWakeWordDetectedEvent("noise")));

        Assert.Contains("Unsupported speech assistant event", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Reduce_WhenFormsCatalogEngagedAndUnsupportedEvent_ThrowsInvalidOperationException()
    {
        var reducer = new SpeechAssistantReducer();
        var state = SpeechAssistantState.Initial with
        {
            Phase = SpeechAssistantPhase.Engaged,
            ActiveDialog = SpeechAssistantDialogKind.FormsCatalog,
            SelectedIsoCode = "de"
        };

        var exception = Assert.Throws<InvalidOperationException>(() => reducer.Reduce(state, new SpeechAssistantPressedEvent()));

        Assert.Contains("Unsupported speech assistant event", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Reduce_WhenFormSelectionEngagedAndUnsupportedEvent_ThrowsInvalidOperationException()
    {
        var reducer = new SpeechAssistantReducer();
        var state = SpeechAssistantState.Initial with
        {
            Phase = SpeechAssistantPhase.Engaged,
            ActiveDialog = SpeechAssistantDialogKind.FormSelection,
            SelectedIsoCode = "de"
        };

        var exception = Assert.Throws<InvalidOperationException>(() => reducer.Reduce(state, new SpeechAssistantPressedEvent()));

        Assert.Contains("Unsupported speech assistant event", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Reduce_WhenVoiceCommandEngagedAndUnsupportedEvent_ThrowsInvalidOperationException()
    {
        var reducer = new SpeechAssistantReducer();
        var state = SpeechAssistantState.Initial with { Phase = SpeechAssistantPhase.Engaged, ActiveDialog = SpeechAssistantDialogKind.VoiceCommand, SelectedIsoCode = "de" };

        var exception = Assert.Throws<InvalidOperationException>(() => reducer.Reduce(state, new SpeechAssistantPressedEvent()));

        Assert.Contains("Unsupported speech assistant event", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Reduce_WhenCompletedAndUnsupportedEvent_ThrowsInvalidOperationException()
    {
        var reducer = new SpeechAssistantReducer();
        var state = SpeechAssistantState.Initial with { Phase = SpeechAssistantPhase.Completed, SelectedIsoCode = "de" };

        var exception = Assert.Throws<InvalidOperationException>(() => reducer.Reduce(state, new SpeechAssistantPressedEvent()));

        Assert.Contains("Unsupported speech assistant event", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Reduce_WhenUnsupportedPhase_ThrowsInvalidOperationException()
    {
        var reducer = new SpeechAssistantReducer();
        var state = SpeechAssistantState.Initial with { Phase = (SpeechAssistantPhase)123, SelectedIsoCode = "de" };

        var exception = Assert.Throws<InvalidOperationException>(() => reducer.Reduce(state, new SpeechAssistantPressedEvent()));

        Assert.Contains("Unsupported speech assistant phase", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Reduce_WhenEngagedWithUnknownDialog_ThrowsInvalidOperationException()
    {
        var reducer = new SpeechAssistantReducer();
        var state = SpeechAssistantState.Initial with { Phase = SpeechAssistantPhase.Engaged, ActiveDialog = (SpeechAssistantDialogKind)123, SelectedIsoCode = "de" };

        var exception = Assert.Throws<InvalidOperationException>(() => reducer.Reduce(state, new SpeechAssistantPressedEvent()));

        Assert.Contains("Unsupported speech assistant dialog", exception.Message, StringComparison.Ordinal);
    }
}

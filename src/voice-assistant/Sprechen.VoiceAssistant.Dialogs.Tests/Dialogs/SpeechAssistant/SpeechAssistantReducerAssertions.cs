using Sprechen.Speech.State;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class SpeechAssistantReducerAssertions
{
    internal static void CompletedWithSingleDispatch(
        StateUpdate<SpeechAssistantState, SpeechAssistantEvent, SpeechAssistantContext> update)
    {
        Assert.Equal(SpeechAssistantPhase.Completed, update.State.Phase);
        Assert.Null(update.State.ActiveDialog);
        Assert.Collection(update.Effects, effect => Assert.IsType<DispatchSpeechAssistantEventEffect>(effect));
    }
}

using Moq;
using Sprechen.Speech.State;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class LexicalWakeListenerTestOutcomes
{
    internal static (IWakeRuntimeOutcomeSink Sink, List<SpeechAssistantEvent> Events) CreateRecordingOutcomeSink()
    {
        var events = new List<SpeechAssistantEvent>();
        return (CreateRecordingOutcomeSink(events), events);
    }

    internal static IWakeRuntimeOutcomeSink CreateRecordingOutcomeSink(
        List<SpeechAssistantEvent> events)
        => CreateOutcomeSink(RecordedWakeDispatch.RecordEvents(events));

    internal static IWakeRuntimeOutcomeSink CreateOutcomeSink(
        Mock<IEventDispatcher<SpeechAssistantEvent>> dispatcher)
        => new SpeechAssistantWakeRuntimeOutcomeSink(dispatcher.Object);
}

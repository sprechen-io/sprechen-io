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
        List<SpeechAssistantEvent> sink)
    {
        var dispatcher = new Mock<IEventDispatcher<SpeechAssistantEvent>>(MockBehavior.Strict);
        dispatcher
            .Setup(d => d.DispatchAsync(It.IsAny<SpeechAssistantEvent>(), It.IsAny<DispatchMode>(), It.IsAny<CancellationToken>()))
            .Callback<SpeechAssistantEvent, DispatchMode, CancellationToken>((@event, _, _) =>
            {
                lock (sink) { sink.Add(@event); }
            })
            .Returns(ValueTask.CompletedTask);
        return CreateOutcomeSink(dispatcher);
    }

    internal static IWakeRuntimeOutcomeSink CreateOutcomeSink(
        Mock<IEventDispatcher<SpeechAssistantEvent>> dispatcher)
        => new SpeechAssistantWakeRuntimeOutcomeSink(dispatcher.Object);
}

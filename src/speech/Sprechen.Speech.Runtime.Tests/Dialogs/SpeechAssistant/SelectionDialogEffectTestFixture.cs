using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Sprechen.Speech.Runtime.Tests.TestDoubles;
using Sprechen.Speech.State;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class SelectionDialogEffectTestFixture
{
    internal static SpeechAssistantContext CreateContext(
        IFormSelectionDialog? formSelectionDialog = null,
        IFormsCatalogDialog? catalogDialog = null,
        IClientMessageBus? messageBus = null,
        ISpeechAssistantTrace? trace = null)
    {
        var speechClient = new NoOpSpeechInputClient();
        return SpeechAssistantContextTestFactory.Create(
            messageBus is null
                ? new NoOpClientMessageBus().Signals
                : SpeechInteractionSignalsTestFactory.Create(messageBus),
            SpeechAssistantContextTestFactory.CreateSetup(
                new UserLanguageState(),
                Mock.Of<IUserLanguageSettingsWorkflow>()),
            new(speechClient, null, speechClient),
            new(new NoOpTextToSpeechPlayer(), new NoOpEarconPlayer()),
            SpeechAssistantContextTestFactory.CreateWakeDetection(new FixedWakeWordProvider(["Okay"])),
            SpeechAssistantContextTestFactory.CreateDialogs(
                catalogDialog ?? new NoOpFormsCatalogDialog(),
                formSelectionDialog ?? new NoOpFormSelectionDialog(),
                new NoOpVoiceCommandDialog()),
            new(NullLogger<SpeechAssistantService>.Instance, trace));
    }

    internal static Mock<IEventDispatcher<SpeechAssistantEvent>> CreateDispatcher(Action<SpeechAssistantEvent> onDispatched)
    {
        ArgumentNullException.ThrowIfNull(onDispatched);

        var dispatcher = new Mock<IEventDispatcher<SpeechAssistantEvent>>(MockBehavior.Strict);
        dispatcher
            .Setup(d => d.DispatchAsync(It.IsAny<SpeechAssistantEvent>(), DispatchMode.Enqueue, It.IsAny<CancellationToken>()))
            .Callback<SpeechAssistantEvent, DispatchMode, CancellationToken>((@event, _, _) => onDispatched(@event))
            .Returns(ValueTask.CompletedTask);
        return dispatcher;
    }

    internal static Mock<IClientMessageBus> ExpectFailurePublication(SpeechErrorCode errorCode, string failureMessage)
    {
        var messageBus = new Mock<IClientMessageBus>(MockBehavior.Strict);
        messageBus
            .Setup(bus => bus.PublishAsync(It.Is<SpeechCaptureFailed>(message =>
                message.ErrorCode == errorCode && message.Message == failureMessage)))
            .Returns(ValueTask.CompletedTask);
        return messageBus;
    }

    internal sealed class EnqueuedEventCapture
    {
        internal EnqueuedEventCapture()
        {
            Dispatcher = CreateDispatcher(@event => Event = @event);
        }

        internal Mock<IEventDispatcher<SpeechAssistantEvent>> Dispatcher { get; }
        internal SpeechAssistantEvent? Event { get; private set; }
    }
}

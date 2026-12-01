using System.Linq.Expressions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Sprechen.Speech.State;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal sealed class VoiceCommandPreferenceEffectFixture
{
    public Mock<IUserLanguageSettingsWorkflow> Workflow { get; } = new(MockBehavior.Strict);

    public SpeechAssistantContext CreateContext(
        ISpeechInteractionSignals signals,
        ISpeechAssistantTrace? trace = null)
        => SpeechAssistantContextTestFactory.Create(
            signals,
            SpeechAssistantContextTestFactory.CreateSetup(new UserLanguageState(), Workflow.Object),
            new(
                Mock.Of<ISpeechInputClient>(),
                null,
                Mock.Of<ISpeechInputClient>()),
            new(Mock.Of<ITextToSpeechPlayer>(), Mock.Of<IEarconPlayer>()),
            SpeechAssistantContextTestFactory.CreateWakeDetection(Mock.Of<IWakeWordProvider>()),
            SpeechAssistantContextTestFactory.CreateDialogs(
                new NoOpFormsCatalogDialog(),
                new NoOpFormSelectionDialog(),
                Mock.Of<IVoiceCommandDialog>()),
            new(NullLogger<SpeechAssistantService>.Instance, trace));

    public static Mock<IEventDispatcher<SpeechAssistantEvent>> ExpectEnqueued<TEvent>(
        Expression<Func<TEvent, bool>> matches)
        where TEvent : SpeechAssistantEvent
    {
        var dispatcher = new Mock<IEventDispatcher<SpeechAssistantEvent>>(MockBehavior.Strict);
        dispatcher
            .Setup(d => d.DispatchAsync(It.Is<TEvent>(matches), DispatchMode.Enqueue, It.IsAny<CancellationToken>()))
            .Returns(ValueTask.CompletedTask);
        return dispatcher;
    }

    public static Mock<IEventDispatcher<SpeechAssistantEvent>> ExpectEnqueued<TEvent>()
        where TEvent : SpeechAssistantEvent
    {
        var dispatcher = new Mock<IEventDispatcher<SpeechAssistantEvent>>(MockBehavior.Strict);
        dispatcher
            .Setup(d => d.DispatchAsync(It.IsAny<TEvent>(), DispatchMode.Enqueue, It.IsAny<CancellationToken>()))
            .Returns(ValueTask.CompletedTask);
        return dispatcher;
    }

    public async Task ExecuteAndVerifyAsync(
        IStateEffect<SpeechAssistantEvent, SpeechAssistantContext> effect,
        SpeechAssistantContext context,
        Mock<IEventDispatcher<SpeechAssistantEvent>> dispatcher,
        Mock<IClientMessageBus>? messageBus = null)
    {
        await effect.ExecuteAsync(context, dispatcher.Object, CancellationToken.None);

        Workflow.VerifyAll();
        messageBus?.VerifyAll();
        dispatcher.VerifyAll();
    }
}

using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

public sealed class ApplyVoiceCommandPolitenessChangeEffectTests
{
    [Fact]
    public async Task ExecuteAsync_WhenWorkflowSucceeds_DispatchesPolitenessChangedEvent()
    {
        var fixture = new VoiceCommandPreferenceEffectFixture();
        fixture.Workflow
            .Setup(owner => owner.SaveSelectedPolitenessAsync(PolitenessLevel.Informal, It.IsAny<CancellationToken>()))
            .Returns(ValueTask.FromResult(new UserLanguageSettings("de", PolitenessLevel.Informal)));

        var context = fixture.CreateContext(new NoOpClientMessageBus().Signals);
        var dispatcher = VoiceCommandPreferenceEffectFixture.ExpectEnqueued<SpeechAssistantVoiceCommandPolitenessChangedEvent>(
            evt => evt.SelectedPolitenessLevel == PolitenessLevel.Informal);

        await fixture.ExecuteAndVerifyAsync(new ApplyVoiceCommandPolitenessChangeEffect(PolitenessLevel.Informal), context, dispatcher);
    }

    [Fact]
    public async Task ExecuteAsync_WhenWorkflowThrows_PublishesFailureAndDispatchesFailureEvent()
    {
        var fixture = new VoiceCommandPreferenceEffectFixture();
        fixture.Workflow
            .Setup(owner => owner.SaveSelectedPolitenessAsync(PolitenessLevel.Informal, It.IsAny<CancellationToken>()))
            .Returns((PolitenessLevel? _, CancellationToken _) =>
                ValueTask.FromException<UserLanguageSettings>(new InvalidOperationException("boom")));

        var messageBus = new Mock<IClientMessageBus>(MockBehavior.Strict);
        messageBus
            .Setup(bus => bus.PublishAsync(It.Is<SpeechCaptureFailed>(message =>
                message.ErrorCode == SpeechErrorCode.VoiceCommandPolitenessChangeFailed
                && message.Message == "Applying in-session politeness change failed.")))
            .Returns(ValueTask.CompletedTask);

        var context = fixture.CreateContext(SpeechInteractionSignalsTestFactory.Create(messageBus.Object));
        var dispatcher = VoiceCommandPreferenceEffectFixture.ExpectEnqueued<SpeechAssistantVoiceCommandPolitenessChangeFailedEvent>();

        await fixture.ExecuteAndVerifyAsync(
            new ApplyVoiceCommandPolitenessChangeEffect(PolitenessLevel.Informal), context, dispatcher, messageBus);
    }
}

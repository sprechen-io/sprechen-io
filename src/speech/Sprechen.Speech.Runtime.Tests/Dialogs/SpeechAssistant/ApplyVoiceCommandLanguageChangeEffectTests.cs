using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

public sealed class ApplyVoiceCommandLanguageChangeEffectTests
{
    [Fact]
    public async Task ExecuteAsync_WhenWorkflowSucceeds_DispatchesLanguageChangedEvent()
    {
        var fixture = new VoiceCommandPreferenceEffectFixture();
        fixture.Workflow
            .Setup(owner => owner.SaveSelectedLanguageAsync("en", It.IsAny<CancellationToken>()))
            .Returns(ValueTask.FromResult(new UserLanguageSettings("en", PolitenessLevel.Formal)));

        var context = fixture.CreateContext(new NoOpClientMessageBus().Signals);
        var dispatcher = VoiceCommandPreferenceEffectFixture.ExpectEnqueued<SpeechAssistantVoiceCommandLanguageChangedEvent>(
            evt => evt.NormalizedIsoCode == "en");

        await fixture.ExecuteAndVerifyAsync(new ApplyVoiceCommandLanguageChangeEffect("en"), context, dispatcher);
    }

    [Fact]
    public async Task ExecuteAsync_WhenWorkflowThrows_PublishesFailureAndDispatchesFailureEvent()
    {
        var fixture = new VoiceCommandPreferenceEffectFixture();
        fixture.Workflow
            .Setup(owner => owner.SaveSelectedLanguageAsync("en", It.IsAny<CancellationToken>()))
            .Returns((string? _, CancellationToken _) =>
                ValueTask.FromException<UserLanguageSettings>(new InvalidOperationException("boom")));

        var messageBus = new Mock<IClientMessageBus>(MockBehavior.Strict);
        messageBus
            .Setup(bus => bus.PublishAsync(It.Is<SpeechCaptureFailed>(message =>
                message.ErrorCode == SpeechErrorCode.VoiceCommandLanguageChangeFailed
                && message.Message == "Applying in-session language change failed.")))
            .Returns(ValueTask.CompletedTask);

        var context = fixture.CreateContext(SpeechInteractionSignalsTestFactory.Create(messageBus.Object));
        var dispatcher = VoiceCommandPreferenceEffectFixture.ExpectEnqueued<SpeechAssistantVoiceCommandLanguageChangeFailedEvent>();

        await fixture.ExecuteAndVerifyAsync(
            new ApplyVoiceCommandLanguageChangeEffect("en"), context, dispatcher, messageBus);
    }
}

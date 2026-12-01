using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Speech.State;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

public sealed class VoiceCommandPreferenceEffectFailureTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ExecuteAsync_WhenCallerCancelsDuringPersistence_PropagatesCancellation(bool changeLanguage)
    {
        using var caller = new CancellationTokenSource();
        var fixture = new VoiceCommandPreferenceEffectFixture();
        var effect = CreateEffect(fixture, changeLanguage, observedToken =>
        {
            Assert.Equal(caller.Token, observedToken);
            Assert.False(observedToken.IsCancellationRequested);
            caller.Cancel();
            return ValueTask.FromCanceled<UserLanguageSettings>(observedToken);
        });
        var messageBus = new Mock<IClientMessageBus>(MockBehavior.Strict);
        var context = fixture.CreateContext(SpeechInteractionSignalsTestFactory.Create(messageBus.Object));
        var dispatcher = new Mock<IEventDispatcher<SpeechAssistantEvent>>(MockBehavior.Strict);

        var exception = await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => effect.ExecuteAsync(context, dispatcher.Object, caller.Token).AsTask());

        Assert.Equal(caller.Token, exception.CancellationToken);
        fixture.Workflow.VerifyAll();
        messageBus.VerifyNoOtherCalls();
        dispatcher.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ExecuteAsync_WhenPersistenceCancelsIndependently_ReportsPreferenceFailure(bool changeLanguage)
    {
        using var persistence = new CancellationTokenSource();
        persistence.Cancel();
        await AssertPreferenceFailureAsync(changeLanguage, observedToken =>
        {
            Assert.Equal(CancellationToken.None, observedToken);
            return ValueTask.FromCanceled<UserLanguageSettings>(persistence.Token);
        });
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ExecuteAsync_WhenPersistedPreferenceIsMissing_ReportsFailureWithSuppliedCorrelation(bool changeLanguage)
    {
        const string correlationId = "preference-trace";
        var scope = changeLanguage
            ? SpeechAssistantTraceScope.LanguageChangeEffect
            : SpeechAssistantTraceScope.PolitenessChangeEffect;
        var trace = new Mock<ISpeechAssistantTrace>(MockBehavior.Strict);
        trace
            .Setup(sink => sink.WriteAsync(
                correlationId, scope, It.IsAny<SpeechAssistantTraceLevel>(), It.IsAny<string>(), CancellationToken.None))
            .Returns(ValueTask.CompletedTask);
        var persisted = changeLanguage
            ? new UserLanguageSettings("invalid", PolitenessLevel.Formal)
            : new UserLanguageSettings("de", null);

        await AssertPreferenceFailureAsync(
            changeLanguage, _ => ValueTask.FromResult(persisted), $"  {correlationId}  ", trace.Object);

        trace.Verify(sink => sink.WriteAsync(
            correlationId, scope, SpeechAssistantTraceLevel.Information, It.IsAny<string>(), CancellationToken.None), Times.Once);
        trace.Verify(sink => sink.WriteAsync(
            correlationId, scope, SpeechAssistantTraceLevel.Error, It.IsAny<string>(), CancellationToken.None), Times.Once);
        trace.VerifyNoOtherCalls();
    }

    private static async Task AssertPreferenceFailureAsync(
        bool changeLanguage,
        Func<CancellationToken, ValueTask<UserLanguageSettings>> persist,
        string? correlationId = null,
        ISpeechAssistantTrace? trace = null)
    {
        var fixture = new VoiceCommandPreferenceEffectFixture();
        var effect = CreateEffect(fixture, changeLanguage, persist, correlationId);
        var expectedError = changeLanguage
            ? SpeechErrorCode.VoiceCommandLanguageChangeFailed
            : SpeechErrorCode.VoiceCommandPolitenessChangeFailed;
        var messageBus = new Mock<IClientMessageBus>(MockBehavior.Strict);
        messageBus
            .Setup(bus => bus.PublishAsync(It.Is<SpeechCaptureFailed>(message => message.ErrorCode == expectedError)))
            .Returns(ValueTask.CompletedTask);
        var context = fixture.CreateContext(SpeechInteractionSignalsTestFactory.Create(messageBus.Object), trace);
        var dispatcher = changeLanguage
            ? VoiceCommandPreferenceEffectFixture.ExpectEnqueued<SpeechAssistantVoiceCommandLanguageChangeFailedEvent>()
            : VoiceCommandPreferenceEffectFixture.ExpectEnqueued<SpeechAssistantVoiceCommandPolitenessChangeFailedEvent>();

        await fixture.ExecuteAndVerifyAsync(effect, context, dispatcher, messageBus);

        messageBus.Verify(bus => bus.PublishAsync(It.IsAny<SpeechCaptureFailed>()), Times.Once);
        dispatcher.Verify(d => d.DispatchAsync(
            It.IsAny<SpeechAssistantEvent>(), DispatchMode.Enqueue, CancellationToken.None), Times.Once);
    }

    private static IStateEffect<SpeechAssistantEvent, SpeechAssistantContext> CreateEffect(
        VoiceCommandPreferenceEffectFixture fixture,
        bool changeLanguage,
        Func<CancellationToken, ValueTask<UserLanguageSettings>> persist,
        string? correlationId = null)
    {
        if (changeLanguage)
        {
            fixture.Workflow
                .Setup(owner => owner.SaveSelectedLanguageAsync("en", It.IsAny<CancellationToken>()))
                .Returns((string? _, CancellationToken token) => persist(token));
            return new ApplyVoiceCommandLanguageChangeEffect("en", correlationId);
        }

        fixture.Workflow
            .Setup(owner => owner.SaveSelectedPolitenessAsync(PolitenessLevel.Informal, It.IsAny<CancellationToken>()))
            .Returns((PolitenessLevel? _, CancellationToken token) => persist(token));
        return new ApplyVoiceCommandPolitenessChangeEffect(PolitenessLevel.Informal, correlationId);
    }
}

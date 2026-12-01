using Moq;
using Sprechen.Speech.State;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(ListenForWakeWordEffectTests))]
public sealed class ListenForWakeWordEffectSetupTests
{
    [Fact]
    public void WakeWordInteractionDependencies_WhenModeAwareCaptureClientIsNull_Throws()
    {
        var exception = Assert.Throws<ArgumentNullException>(() =>
            new SpeechAssistantWakeWordInteractionDependencies(
                null!,
                Mock.Of<IContinuousSegmentStreamSource>()));

        Assert.Equal("modeAwareSpeechCaptureClient", exception.ParamName);
    }

    [Fact]
    public async Task ExecuteAsync_WhenIsoCodeMissing_ReturnsWithoutDispatching()
    {
        var speechClient = new QueuedSpeechInputClient();
        var context = new WakeWordEffectScenario(speechClient).CreateContext();

        var dispatcher = new Mock<IEventDispatcher<SpeechAssistantEvent>>(MockBehavior.Strict);

        var effect = new ListenForWakeWordEffect(selectedIsoCode: null);
        await effect.ExecuteAsync(context, dispatcher.Object, CancellationToken.None);
    }

    [Fact]
    public async Task ExecuteAsync_WhenWakeWordProviderThrows_DispatchesWakeWordListenerFailedEvent()
    {
        var speechClient = new Mock<ISpeechInputClient>(MockBehavior.Strict);
        var trace = new RecordingSpeechAssistantTrace();

        var wakeWordProvider = new Mock<IWakeWordProvider>(MockBehavior.Strict);
        wakeWordProvider
            .Setup(provider => provider.GetWakeWordInventoryAsync("de", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("boom"));

        var context = new WakeWordEffectScenario(speechClient.Object, wakeWordProvider.Object)
            .CreateContext(speechAssistantTrace: trace);
        var dispatchedEvents = new List<SpeechAssistantEvent>();
        var dispatcher = new Mock<IEventDispatcher<SpeechAssistantEvent>>(MockBehavior.Strict);
        dispatcher
            .Setup(d => d.DispatchAsync(It.IsAny<SpeechAssistantEvent>(), DispatchMode.Interrupt, It.IsAny<CancellationToken>()))
            .Callback<SpeechAssistantEvent, DispatchMode, CancellationToken>((@event, _, _) => dispatchedEvents.Add(@event))
            .Returns(ValueTask.CompletedTask);

        var effect = new ListenForWakeWordEffect("de");

        await effect.ExecuteAsync(context, dispatcher.Object, CancellationToken.None);

        Assert.Collection(
            dispatchedEvents,
            @event => Assert.IsType<SpeechAssistantWakeWordListenerFailedEvent>(@event));
        Assert.Contains(
            trace.Entries,
            entry => entry.Scope == SpeechAssistantTraceScope.WakeWordEffect
                && entry.Level == SpeechAssistantTraceLevel.Error
                && entry.Message == "Wake-word listener setup failed.");
        speechClient.Verify(client => client.RecordAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ExecuteAsync_WhenCallerCancelsDuringInventoryLoad_PropagatesCancellationWithoutDispatching()
    {
        using var cancellation = new CancellationTokenSource();
        var token = cancellation.Token;
        var wakeWordProvider = new Mock<IWakeWordProvider>(MockBehavior.Strict);
        wakeWordProvider
            .Setup(provider => provider.GetWakeWordInventoryAsync("de", token))
            .Returns(() =>
            {
                cancellation.Cancel();
                return Task.FromCanceled<WakeWordInventory>(token);
            });

        var speechClient = new Mock<ISpeechInputClient>(MockBehavior.Strict);
        var trace = new RecordingSpeechAssistantTrace();
        var context = new WakeWordEffectScenario(speechClient.Object, wakeWordProvider.Object)
            .CreateContext(speechAssistantTrace: trace);
        var dispatcher = new Mock<IEventDispatcher<SpeechAssistantEvent>>(MockBehavior.Strict);
        var effect = new ListenForWakeWordEffect("de");

        var exception = await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => effect.ExecuteAsync(context, dispatcher.Object, token).AsTask());

        Assert.Equal(token, exception.CancellationToken);
        wakeWordProvider.Verify(provider => provider.GetWakeWordInventoryAsync("de", token), Times.Once);
        dispatcher.VerifyNoOtherCalls();
        speechClient.VerifyNoOtherCalls();
        var entry = Assert.Single(trace.Entries);
        Assert.Equal(SpeechAssistantTraceScope.WakeWordEffect, entry.Scope);
        Assert.Equal(SpeechAssistantTraceLevel.Information, entry.Level);
        Assert.Equal("Wake-word listener started for languageCode=de.", entry.Message);
    }
}

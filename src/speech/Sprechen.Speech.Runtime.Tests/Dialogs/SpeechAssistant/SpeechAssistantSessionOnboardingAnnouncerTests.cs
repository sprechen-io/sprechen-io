using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Moq.Language;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Speech.Runtime.Tests.TestDoubles;
using Sprechen.Speech.State;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

public sealed class SpeechAssistantSessionOnboardingAnnouncerTests
{
    private static readonly TimeSpan TestTimeout = TimeSpan.FromSeconds(5);

    [Fact]
    public async Task AnnounceOnceAsync_WhenCallsOverlap_WaitsForSingleAnnouncement()
    {
        var playback = new BlockingFirstPlayback();
        var announcer = CreateAnnouncer(playback.Player.Object);

        var first = announcer.AnnounceOnceAsync("de", CancellationToken.None).AsTask();
        await playback.Started.WaitAsync(TestTimeout);
        var second = announcer.AnnounceOnceAsync("de", CancellationToken.None).AsTask();

        await Task.Yield();
        Assert.False(second.IsCompleted, "A concurrent caller may not pass onboarding while the owner is still speaking.");

        playback.Release();
        await Task.WhenAll(first, second).WaitAsync(TestTimeout);

        Assert.Equal(2, playback.CallCount);
        VerifySuccessfulAnnouncement(playback.Player);
    }

    [Fact]
    public async Task AnnounceOnceAsync_WhenWaitingCallerCancels_PropagatesWithoutCancelingActiveAnnouncement()
    {
        var playback = new BlockingFirstPlayback();
        var announcer = CreateAnnouncer(playback.Player.Object);

        var activeAnnouncement = announcer.AnnounceOnceAsync("de", CancellationToken.None).AsTask();
        await playback.Started.WaitAsync(TestTimeout);
        using var waitingCallerCancellation = new CancellationTokenSource();
        var waitingCaller = announcer
            .AnnounceOnceAsync("de", waitingCallerCancellation.Token)
            .AsTask();

        waitingCallerCancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => waitingCaller);
        Assert.False(activeAnnouncement.IsCompleted, "Canceling a waiter may not cancel the active announcement.");

        playback.Release();
        await activeAnnouncement.WaitAsync(TestTimeout);

        Assert.Equal(2, playback.CallCount);
        VerifySuccessfulAnnouncement(playback.Player);
    }

    [Fact]
    public async Task AnnounceOnceAsync_WhenIntroFails_RetriesWholeAnnouncement()
    {
        var failure = new InvalidOperationException("intro failed");
        var textToSpeech = new Mock<ITextToSpeechPlayer>(MockBehavior.Strict);
        ExpectPlaybackSequence(textToSpeech)
            .ThrowsAsync(failure)
            .Returns(Task.CompletedTask)
            .Returns(Task.CompletedTask);
        var announcer = CreateAnnouncer(textToSpeech.Object);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => announcer.AnnounceOnceAsync("de", CancellationToken.None).AsTask());
        await announcer.AnnounceOnceAsync("de", CancellationToken.None);

        Assert.Same(failure, exception);
        VerifySuccessfulAnnouncement(textToSpeech, expectedIntroCalls: 2);
    }

    [Fact]
    public async Task AnnounceOnceAsync_WhenRepeatHintFails_RetriesWholeAnnouncement()
    {
        var failure = new InvalidOperationException("repeat hint failed");
        var textToSpeech = new Mock<ITextToSpeechPlayer>(MockBehavior.Strict);
        ExpectPlaybackSequence(textToSpeech)
            .Returns(Task.CompletedTask)
            .ThrowsAsync(failure)
            .Returns(Task.CompletedTask)
            .Returns(Task.CompletedTask);
        var announcer = CreateAnnouncer(textToSpeech.Object);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => announcer.AnnounceOnceAsync("de", CancellationToken.None).AsTask());
        await announcer.AnnounceOnceAsync("de", CancellationToken.None);

        Assert.Same(failure, exception);
        VerifySuccessfulAnnouncement(textToSpeech, expectedIntroCalls: 2, expectedRepeatHintCalls: 2);
    }

    private static ISetupSequentialResult<Task> ExpectPlaybackSequence(Mock<ITextToSpeechPlayer> player)
        => player.SetupSequence(tts => tts.SpeakAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<CancellationToken>()));

    private sealed class BlockingFirstPlayback
    {
        private readonly TaskCompletionSource _firstCallStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _releaseFirstCall = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _callCount;

        public Mock<ITextToSpeechPlayer> Player { get; } = new(MockBehavior.Strict);
        public Task Started => _firstCallStarted.Task;
        public int CallCount => Volatile.Read(ref _callCount);

        public BlockingFirstPlayback()
        {
            Player
                .Setup(player => player.SpeakAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()))
                .Returns(async (string _, string _, CancellationToken cancellationToken) =>
                {
                    if (Interlocked.Increment(ref _callCount) == 1)
                    {
                        _firstCallStarted.TrySetResult();
                        await _releaseFirstCall.Task.WaitAsync(cancellationToken);
                    }
                });
        }

        public void Release() => _releaseFirstCall.TrySetResult();
    }

    private static SpeechAssistantSessionOnboardingAnnouncer CreateAnnouncer(ITextToSpeechPlayer textToSpeechPlayer)
    {
        var userLanguageState = new UserLanguageState();
        userLanguageState.SetSelectedIsoCode("de");
        userLanguageState.SetSelectedPolitenessLevel(PolitenessLevel.Formal);
        var context = SpeechAssistantContextTestFactory.Create(
            SpeechInteractionSignalsTestFactory.Create(Mock.Of<IClientMessageBus>()),
            SpeechAssistantContextTestFactory.CreateSetup(userLanguageState, Mock.Of<IUserLanguageSettingsWorkflow>()),
            new(
                Mock.Of<ISpeechInputClient>(),
                null,
                Mock.Of<ISpeechInputClient>()),
            new(textToSpeechPlayer, Mock.Of<IEarconPlayer>()),
            SpeechAssistantContextTestFactory.CreateWakeDetection(Mock.Of<IWakeWordProvider>()),
            SpeechAssistantContextTestFactory.CreateDialogs(
                new NoOpFormsCatalogDialog(),
                new NoOpFormSelectionDialog(),
                Mock.Of<IVoiceCommandDialog>()),
            new(NullLogger<SpeechAssistantService>.Instance));

        return new SpeechAssistantSessionOnboardingAnnouncer(
            context.SetupDependencies,
            context.InteractionDependencies);
    }

    private static void VerifySuccessfulAnnouncement(
        Mock<ITextToSpeechPlayer> textToSpeech,
        int expectedIntroCalls = 1,
        int expectedRepeatHintCalls = 1)
    {
        var intro = FormDialogFlowPromptTextResolver.GetSessionWakeWordIntroPrompt("de", PolitenessLevel.Formal);
        var repeatHint = FormDialogFlowPromptTextResolver.GetSessionRepeatHintPrompt("de", PolitenessLevel.Formal);

        textToSpeech.Verify(
            player => player.SpeakAsync(intro, "de", It.IsAny<CancellationToken>()),
            Times.Exactly(expectedIntroCalls));
        textToSpeech.Verify(
            player => player.SpeakAsync(repeatHint, "de", It.IsAny<CancellationToken>()),
            Times.Exactly(expectedRepeatHintCalls));
        textToSpeech.VerifyNoOtherCalls();
    }
}

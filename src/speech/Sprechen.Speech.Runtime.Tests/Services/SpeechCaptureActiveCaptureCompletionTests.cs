using Bunit;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using static Sprechen.Speech.Runtime.Tests.Services.ActiveCaptureCoordinatorTestSetup;
using static Sprechen.Speech.Runtime.Tests.Services.SpeechCaptureClientTestSetup;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(nameof(SpeechCaptureActiveCaptureTestCollection))]
public sealed class SpeechCaptureActiveCaptureCompletionTests : TestContext
{
    [Fact]
    public async Task CaptureAsync_WhenSpeechCompletes_ClearsPendingCaptureAndAllowsNextCapture()
    {
        var browserDebugConsole = await InMemoryBrowserDebugConsole.CreateEnabledAsync();
        using var coordinator = CreateCoordinator(browserDebugConsole, out var ring);

        var firstCapture = StartListeningCapture(coordinator, cancellationToken: CancellationToken.None);
        await WaitForListeningCaptureArmedAsync(browserDebugConsole, expectedCount: 1);

        await CompleteListeningCaptureAsync(coordinator, ring);

        var firstUtterance = await firstCapture.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.NotEmpty(firstUtterance.Chunks);

        var secondCapture = StartListeningCapture(coordinator, cancellationToken: CancellationToken.None);
        await WaitForListeningCaptureArmedAsync(browserDebugConsole, expectedCount: 2);

        await CompleteListeningCaptureAsync(coordinator, ring);

        var secondUtterance = await secondCapture.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.NotEmpty(secondUtterance.Chunks);
    }

    [Fact]
    public async Task CaptureAsync_WhenCallerCancellationIsRequested_CancelsCaptureAndClearsPendingCapture()
    {
        var browserDebugConsole = await InMemoryBrowserDebugConsole.CreateEnabledAsync();
        using var coordinator = CreateCoordinator(browserDebugConsole, out var ring);
        using var cancellation = new CancellationTokenSource();

        var capture = StartListeningCapture(coordinator, cancellation.Token);
        await WaitForListeningCaptureArmedAsync(browserDebugConsole, expectedCount: 1);

        await cancellation.CancelAsync();

        await Assert.ThrowsAsync<TaskCanceledException>(() => capture.WaitAsync(TimeSpan.FromSeconds(5)));

        var nextCapture = StartListeningCapture(coordinator, cancellationToken: CancellationToken.None);
        await WaitForListeningCaptureArmedAsync(browserDebugConsole, expectedCount: 2);
        await CompleteListeningCaptureAsync(coordinator, ring);

        var utterance = await nextCapture.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.NotEmpty(utterance.Chunks);
    }

    [Fact]
    public async Task CaptureAsync_WhenCallerCancelsAfterRegistration_ReleasesSlotBeforeCaptureReturns()
    {
        const string scope = "speech-capture";
        const string armedMessage = "capture armed mode=Listening startContext=CleanListening";
        var timeout = TimeSpan.FromSeconds(5);
        var captureArmed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var resumeArming = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var browserDebugConsole = new Mock<IBrowserDebugConsole>();
        browserDebugConsole.Setup(console => console.WriteAsync(scope, armedMessage, CancellationToken.None))
            .Returns(() =>
            {
                // Die optionale Ausgabe wartet nicht auf den Rückgabewert. Deshalb hält
                // der Aufruf selbst die Aufnahme vor der Blocküberwachung an.
                captureArmed.SetResult();
                resumeArming.Task.GetAwaiter().GetResult();
                return ValueTask.CompletedTask;
            });
        using var coordinator = CreateCoordinator(browserDebugConsole.Object, out var ring);
        using var caller = new CancellationTokenSource();

        var capture = Task.Run(() => StartListeningCapture(coordinator, caller.Token));
        try
        {
            await captureArmed.Task.WaitAsync(timeout);
            await caller.CancelAsync().WaitAsync(timeout);
            await CompleteListeningCaptureAsync(coordinator, ring).WaitAsync(timeout);
        }
        finally
        {
            resumeArming.SetResult();
        }

        var terminal = await Assert.ThrowsAsync<TaskCanceledException>(() => capture.WaitAsync(timeout));
        Assert.True(capture.IsCanceled);
        Assert.Equal(caller.Token, terminal.CancellationToken);
        browserDebugConsole.Verify(
            console => console.WriteAsync(scope, "speech onset confirmed", CancellationToken.None), Times.Never);

        var nextCaptureArmed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        browserDebugConsole.Setup(console => console.WriteAsync(scope, armedMessage, CancellationToken.None))
            .Callback(() => nextCaptureArmed.SetResult())
            .Returns(ValueTask.CompletedTask);
        var nextCapture = StartListeningCapture(coordinator, CancellationToken.None);
        await nextCaptureArmed.Task.WaitAsync(timeout);
        await CompleteListeningCaptureAsync(coordinator, ring).WaitAsync(timeout);

        var utterance = await nextCapture.WaitAsync(timeout);
        Assert.NotEmpty(utterance.Chunks);
        browserDebugConsole.Verify(
            console => console.WriteAsync(scope, "speech onset confirmed", CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task FailActiveCapture_WhenCaptureIsArmed_FailsCaptureAndClearsPendingCapture()
    {
        var browserDebugConsole = await InMemoryBrowserDebugConsole.CreateEnabledAsync();
        using var coordinator = CreateCoordinator(browserDebugConsole, out var ring);
        var failure = new InvalidOperationException("forced active capture failure");

        var capture = StartListeningCapture(coordinator, cancellationToken: CancellationToken.None);
        await WaitForListeningCaptureArmedAsync(browserDebugConsole, expectedCount: 1);

        coordinator.FailActiveCapture(failure);

        var actual = await Assert.ThrowsAsync<InvalidOperationException>(() => capture.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Same(failure, actual);

        var nextCapture = StartListeningCapture(coordinator, cancellationToken: CancellationToken.None);
        await WaitForListeningCaptureArmedAsync(browserDebugConsole, expectedCount: 2);
        await CompleteListeningCaptureAsync(coordinator, ring);

        var utterance = await nextCapture.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.NotEmpty(utterance.Chunks);
    }

    [Fact]
    public async Task CaptureAsync_WhenSegmenterCompletesWithNoSpeechException_FailsCaptureAndClearsPendingCapture()
    {
        var browserDebugConsole = await InMemoryBrowserDebugConsole.CreateEnabledAsync();
        using var coordinator = CreateCoordinator(
            browserDebugConsole,
            out var ring,
            new PcmSpeechCaptureSegmenterOptions
            {
                SpeechStartConfirmation = TimeSpan.FromMilliseconds(40),
                TailSilence = TimeSpan.FromMilliseconds(20),
                MaxInitialSilence = TimeSpan.FromMilliseconds(40),
            });

        var capture = StartListeningCaptureWithInitialSilence(
            coordinator,
            initialSilenceTimeout: TimeSpan.FromMilliseconds(40),
            cancellationToken: CancellationToken.None);
        await WaitForListeningCaptureArmedAsync(browserDebugConsole, expectedCount: 1);

        for (var i = 0; i < 3; i++)
        {
            await ProcessChunkAsync(coordinator, ring, CreateSilenceChunkMs(20));
        }

        await Assert.ThrowsAsync<NoSpeechDetectedException>(() => capture.WaitAsync(TimeSpan.FromSeconds(5)));

        var nextCapture = StartListeningCapture(coordinator, cancellationToken: CancellationToken.None);
        await WaitForListeningCaptureArmedAsync(browserDebugConsole, expectedCount: 2);
        await CompleteListeningCaptureAsync(coordinator, ring);

        var utterance = await nextCapture.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.NotEmpty(utterance.Chunks);
    }

    [Fact]
    public async Task CaptureAsync_WhenSpeechCompletes_UtteranceAndReportShareTheSameTurnId()
    {
        // Dieselbe TurnId verbindet das erfasste Audio mit seinem Diagnosebericht.
        var reporter = new CapturingReporter();
        var browserDebugConsole = await InMemoryBrowserDebugConsole.CreateEnabledAsync();
        var optionsFactory = new SpeechCaptureSegmenterOptionsFactory(
            Options.Create(new SpeechCaptureClientOptions()),
            Options.Create(CreateFastSegmenterOptions()));
        var factory = new SpeechCaptureSegmenterFactory(optionsFactory);
        var ring = new InMemorySpeechSampleRing(maxLookbackMs: 5_000);
        using var coordinator = ActiveCaptureCoordinatorTestFactory.Create(
            new Mock<IUserSpeechBargeInHandler>(MockBehavior.Strict).Object,
            new ActiveCaptureTrace(
                browserDebugConsole,
                NullLogger<SpeechCaptureActiveCaptureCoordinator>.Instance,
                reporter),
            factory,
            ring,
            TestMicGateInfrastructure.NoOpState());

        var capture = StartListeningCapture(coordinator, cancellationToken: CancellationToken.None);
        await WaitForListeningCaptureArmedAsync(browserDebugConsole, expectedCount: 1);
        await CompleteListeningCaptureAsync(coordinator, ring);

        var utterance = await capture.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.NotNull(utterance.TurnId);
        var report = Assert.Single(reporter.Reports);
        Assert.Equal(utterance.TurnId, report.TurnId);
    }
}

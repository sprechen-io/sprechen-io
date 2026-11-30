using Bunit;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Sprechen.Speech.App.ClientInfrastructure.Services;
using Sprechen.Speech.App.Contracts.Services;
using Sprechen.Speech.Runtime.Tests.TestDoubles;
using static Sprechen.Speech.Runtime.Tests.Services.SpeechCaptureClientTestSetup;

namespace Sprechen.Speech.Runtime.Tests.Services;

public sealed class SpeechCaptureClientTests : TestContext
{
    [Fact]
    public async Task RecordAsync_WhenChunkStreamStalls_ReleasesSessionBeforeRetry()
    {
        var recorder = new ControlledMicrophoneRecorder();
        var settings = CreateCaptureSettings();
        var earconPlaybackState = CreateIdleEarconPlaybackState();
        var textToSpeechPlaybackState = CreateTextToSpeechPlaybackState();
        var browserDebugConsole = new InMemoryBrowserDebugConsole();
        await browserDebugConsole.SetEnabledAsync(true, CancellationToken.None);
        await using var client = CreateClient(
            recorder,
            Mock.Of<IUserSpeechBargeInHandler>(),
            earconPlaybackState.Object,
            textToSpeechPlaybackState.Object,
            settings.Object,
            browserDebugConsole,
            new CaptureClientTestOptions
            {
                Capture = new SpeechCaptureClientOptions
                {
                    ChunkArrivalLivenessTimeout = TimeSpan.FromMilliseconds(50),
                },
            });

        await Assert.ThrowsAsync<SpeechCaptureStreamStalledException>(() =>
            client.RecordAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(2)));
        Assert.Equal(1, recorder.ReleaseCallCount);

        using var retryCancellation = new CancellationTokenSource();
        var retry = client.RecordAsync(retryCancellation.Token);
        await WaitUntilAsync(
            () => browserDebugConsole.Entries.Count(entry => entry ==
                "speech-capture: capture armed mode=Listening startContext=CleanListening") == 2,
            TimeSpan.FromSeconds(2));
        Assert.Equal(2, recorder.StartCallCount);

        retryCancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            retry.WaitAsync(TimeSpan.FromSeconds(2)));
    }

    [Fact]
    public async Task DisposeAsync_WaitsForMicrophoneRelease()
    {
        var recordingStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var continueRelease = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var recorder = new ControlledMicrophoneRecorder(
            onReleaseInvoked: () => releaseEntered.TrySetResult(),
            beforeReleaseCompletesAsync: () => continueRelease.Task,
            afterStart: _ => recordingStarted.TrySetResult());
        var client = CreateClient(
            recorder,
            Mock.Of<IUserSpeechBargeInHandler>(),
            CreateIdleEarconPlaybackState().Object,
            CreateTextToSpeechPlaybackState().Object,
            CreateCaptureSettings().Object,
            new NoOpBrowserDebugConsole());
        Task<CapturedSpeechAudio>? record = null;

        try
        {
            record = client.RecordAsync(CancellationToken.None);
            await recordingStarted.Task.WaitAsync(TimeSpan.FromSeconds(2));

            var dispose = client.DisposeAsync().AsTask();
            await releaseEntered.Task.WaitAsync(TimeSpan.FromSeconds(2));
            Assert.False(dispose.IsCompleted);

            continueRelease.TrySetResult();
            await dispose.WaitAsync(TimeSpan.FromSeconds(2));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                record.WaitAsync(TimeSpan.FromSeconds(2)));
        }
        finally
        {
            continueRelease.TrySetResult();
            await client.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(2));
            if (record is not null)
            {
                try
                {
                    await record.WaitAsync(TimeSpan.FromSeconds(2));
                }
                catch (OperationCanceledException)
                {
                }
            }
        }
    }

    [Fact]
    public async Task DisposeAsync_AfterLifecycleShutdown_JoinsPendingSettingsCallback()
    {
        var settingsEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseSettings = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var settings = new Mock<ISpeechCaptureSilenceDebounceSettings>(MockBehavior.Strict);
        settings.Setup(owner => owner.GetSilenceDebounceMsAsync(It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                settingsEntered.TrySetResult();
                return new ValueTask<int>(releaseSettings.Task);
            });
        SpeechCaptureLocalSessionLifecycle? lifecycle = null;
        var client = CreateClient(
            new ControlledMicrophoneRecorder(),
            Mock.Of<IUserSpeechBargeInHandler>(),
            CreateIdleEarconPlaybackState().Object,
            CreateTextToSpeechPlaybackState().Object,
            settings.Object,
            new NoOpBrowserDebugConsole(),
            new CaptureClientTestOptions
            {
                Capture = new SpeechCaptureClientOptions { ShutdownTimeout = TimeSpan.FromSeconds(30) },
                OnLifecycleCreated = created => lifecycle = created,
            });
        Task<CapturedSpeechAudio>? record = null;

        try
        {
            record = client.RecordAsync(CancellationToken.None);
            await settingsEntered.Task.WaitAsync(TimeSpan.FromSeconds(2));
            var shutdownOwner = lifecycle
                ?? throw new InvalidOperationException("The fixture did not expose its lifecycle.");
            await shutdownOwner.ShutdownAsync().WaitAsync(TimeSpan.FromSeconds(2));
            Assert.False(record.IsCompleted);

            // Der Lifecycle ist bereits beendet; hier muss Dispose noch auf den ausstehenden Capture warten.
            var dispose = client.DisposeAsync().AsTask();
            Assert.False(dispose.IsCompleted);

            releaseSettings.TrySetResult(20);
            await dispose.WaitAsync(TimeSpan.FromSeconds(2));
            Assert.True(record.IsCompleted);
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => record);
        }
        finally
        {
            releaseSettings.TrySetResult(20);
            await client.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(2));
            if (record is not null)
            {
                try
                {
                    await record.WaitAsync(TimeSpan.FromSeconds(2));
                }
                catch (OperationCanceledException)
                {
                }
            }
        }
    }

    [Fact]
    public async Task DisposeAsync_WhenSettingsCallbackDoesNotReturn_BoundsCaptureJoin()
    {
        var settingsEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseSettings = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var settings = new Mock<ISpeechCaptureSilenceDebounceSettings>(MockBehavior.Strict);
        settings.Setup(owner => owner.GetSilenceDebounceMsAsync(It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                settingsEntered.TrySetResult();
                return new ValueTask<int>(releaseSettings.Task);
            });
        var client = CreateClient(
            new ControlledMicrophoneRecorder(),
            Mock.Of<IUserSpeechBargeInHandler>(),
            CreateIdleEarconPlaybackState().Object,
            CreateTextToSpeechPlaybackState().Object,
            settings.Object,
            new NoOpBrowserDebugConsole(),
            new CaptureClientTestOptions
            {
                Capture = new SpeechCaptureClientOptions { ShutdownTimeout = TimeSpan.FromMilliseconds(100) },
            });
        Task<CapturedSpeechAudio>? record = null;

        try
        {
            record = client.RecordAsync(CancellationToken.None);
            await settingsEntered.Task.WaitAsync(TimeSpan.FromSeconds(2));

            await client.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(1));
            Assert.False(record.IsCompleted);

            releaseSettings.TrySetResult(20);
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                record.WaitAsync(TimeSpan.FromSeconds(2)));
        }
        finally
        {
            releaseSettings.TrySetResult(20);
            await client.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(2));
            if (record is not null)
            {
                try
                {
                    await record.WaitAsync(TimeSpan.FromSeconds(2));
                }
                catch (OperationCanceledException)
                {
                }
            }
        }
    }

    [Fact]
    public async Task DisposeAsync_DuringPendingMicrophoneAccess_CancelsLifecycleBeforeWaiting()
    {
        var accessEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var recorder = new Mock<IMicrophoneRecorder>(MockBehavior.Strict);
        recorder
            .Setup(candidate => candidate.RequestAccessAsync(It.IsAny<CancellationToken>()))
            .Returns(async (CancellationToken token) =>
            {
                accessEntered.TrySetResult();
                await Task.Delay(Timeout.InfiniteTimeSpan, token).ConfigureAwait(false);
            });
        recorder
            .Setup(candidate => candidate.ReleaseAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var client = CreateClient(
            recorder.Object,
            Mock.Of<IUserSpeechBargeInHandler>(),
            CreateIdleEarconPlaybackState().Object,
            CreateTextToSpeechPlaybackState().Object,
            CreateCaptureSettings().Object,
            new NoOpBrowserDebugConsole());

        var access = client.RequestMicrophoneAccessAsync(CancellationToken.None);
        await accessEntered.Task.WaitAsync(TimeSpan.FromSeconds(2));

        await client.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(2));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => access);
        recorder.Verify(
            candidate => candidate.ReleaseAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task StopAsync_CancelsEveryCaptureAdmittedBeforeTheTerminalTransition()
    {
        var recorder = new ControlledMicrophoneRecorder();
        var secondSettingsEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseSecondSettings = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var settingsCallCount = 0;
        var settings = new Mock<ISpeechCaptureSilenceDebounceSettings>(MockBehavior.Strict);
        settings
            .Setup(service => service.GetSilenceDebounceMsAsync(It.IsAny<CancellationToken>()))
            .Returns((CancellationToken token) =>
            {
                if (Interlocked.Increment(ref settingsCallCount) == 1)
                {
                    return new ValueTask<int>(20);
                }

                secondSettingsEntered.TrySetResult();
                return new ValueTask<int>(releaseSecondSettings.Task.WaitAsync(token));
            });

        var bargeInHandler = new Mock<IUserSpeechBargeInHandler>(MockBehavior.Strict);
        var earconPlaybackState = CreateIdleEarconPlaybackState();
        var textToSpeechPlaybackState = CreateTextToSpeechPlaybackState();
        var browserDebugConsole = new InMemoryBrowserDebugConsole();
        await browserDebugConsole.SetEnabledAsync(true, CancellationToken.None);

        await using var client = CreateClient(
            recorder,
            bargeInHandler.Object,
            earconPlaybackState.Object,
            textToSpeechPlaybackState.Object,
            settings.Object,
            browserDebugConsole);

        var activeCapture = client.RecordAsync(CancellationToken.None);
        await browserDebugConsole.WaitForEntryAsync(
            "speech-capture: capture armed mode=Listening startContext=CleanListening",
            TimeSpan.FromSeconds(1));

        var admittedCapture = client.RecordAsync(CancellationToken.None);
        await secondSettingsEntered.Task.WaitAsync(TimeSpan.FromSeconds(1));

        await client.StopAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(2));
        releaseSecondSettings.TrySetResult(20);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => activeCapture.WaitAsync(TimeSpan.FromSeconds(2)));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => admittedCapture.WaitAsync(TimeSpan.FromSeconds(2)));
        Assert.Equal(1, recorder.StartCallCount);
        Assert.Equal(1, recorder.ReleaseCallCount);
    }

    [Fact]
    public async Task RecordAsync_WhenPreviousSessionFaulted_RestartsMicrophoneSession()
    {
        ConfigureMicrophoneInterop(JSInterop);

        await using var firstRecording = CreateInjectedRecording();
        await using var secondRecording = CreateInjectedRecording();

        var microphoneRecorder = new Mock<IMicrophoneRecorder>(MockBehavior.Strict);
        microphoneRecorder
            .Setup(recorder => recorder.RequestAccessAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        microphoneRecorder
            .SetupSequence(recorder => recorder.StartAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(firstRecording)
            .ReturnsAsync(secondRecording);

        var settings = CreateCaptureSettings();

        var bargeInHandler = new Mock<IUserSpeechBargeInHandler>(MockBehavior.Strict);
        bargeInHandler
            .Setup(handler => handler.OnSpeechCaptureStartingAsync(It.IsAny<CancellationToken>()))
            .Returns(ValueTask.CompletedTask);

        var earconPlaybackState = CreateIdleEarconPlaybackState();

        var textToSpeechPlaybackState = CreateTextToSpeechPlaybackState();

        var browserDebugConsole = new InMemoryBrowserDebugConsole();
        await browserDebugConsole.SetEnabledAsync(true, CancellationToken.None);

        await using var client = CreateClient(
            microphoneRecorder.Object,
            bargeInHandler.Object,
            earconPlaybackState.Object,
            textToSpeechPlaybackState.Object,
            settings.Object,
            browserDebugConsole);

        var firstCaptureTask = client.RecordAsync(CancellationToken.None);
        firstRecording.OnError("boom");

        var firstException = await Assert.ThrowsAsync<InvalidOperationException>(() => firstCaptureTask);
        Assert.Equal("boom", firstException.Message);

        var firstRestartEntry = browserDebugConsole.Entries.Count;
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var secondCaptureTask = client.RecordAsync(cts.Token);
        await browserDebugConsole.WaitForEntryAsync(
            "speech-capture: capture armed mode=Listening startContext=CleanListening",
            TimeSpan.FromSeconds(1),
            cts.Token,
            firstEntryIndex: firstRestartEntry);

        for (var i = 0; i < 6; i++)
        {
            secondRecording.OnChunk(CreateSpeechChunkMs(20));
        }

        FeedClosingSilence(secondRecording, SpeechCaptureMode.Listening);

        var utterance = await secondCaptureTask;

        microphoneRecorder.Verify(recorder => recorder.StartAsync(It.IsAny<CancellationToken>()), Times.Exactly(2));
        Assert.Equal(SpeechAudioMimeType.Pcm, utterance.MimeType);
        Assert.NotEmpty(utterance.Chunks);
    }
}

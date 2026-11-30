using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Sprechen.Speech.Runtime.Tests.Services;
using Sprechen.Speech.Runtime.Tests.TestDoubles;

namespace Sprechen.Speech.Runtime.Tests.Capture;

internal static class CaptureLifecycleTestSetup
{
    internal static SpeechCaptureLocalSessionLifecycle CreateLifecycle(
        IMicrophoneRecorder recorder,
        TimeSpan idleTimeout)
        => CreateLifecycleWithCoordinators(recorder, idleTimeout).Lifecycle;

    internal static (
        SpeechCaptureLocalSessionLifecycle Lifecycle,
        SpeechCaptureSessionCoordinator SessionCoordinator,
        SpeechCaptureActiveCaptureCoordinator ActiveCaptureCoordinator,
        SpeechCaptureChunkDispatcher Dispatcher) CreateLifecycleWithCoordinators(
        IMicrophoneRecorder recorder,
        TimeSpan idleTimeout,
        IMicGateState? micGate = null)
    {
        var ring = new InMemorySpeechSampleRing(maxLookbackMs: 5_000);
        var captureOptions = new SpeechCaptureClientOptions
        {
            LocalSessionIdleTimeout = idleTimeout,
        };
        var segmenterFactory = CreateSegmenterFactory(captureOptions);
        var activeCaptureCoordinator = ActiveCaptureCoordinatorTestFactory.Create(
            new NoOpUserSpeechBargeInHandler(),
            new NoOpBrowserDebugConsole(),
            segmenterFactory,
            ring,
            micGate ?? new StubMicGateState(isHardOff: false));
        var dispatcher = new SpeechCaptureChunkDispatcher(activeCaptureCoordinator);
        var sessionCoordinator = new SpeechCaptureSessionCoordinator(
            recorder,
            ring,
            new SpeechAudioMimeTypeResolver(),
            NullLogger<SpeechCaptureSessionCoordinator>.Instance);

        var lifecycle = new SpeechCaptureLocalSessionLifecycle(
            sessionCoordinator,
            dispatcher,
            Options.Create(captureOptions));
        return (lifecycle, sessionCoordinator, activeCaptureCoordinator, dispatcher);
    }

    internal static SpeechCaptureSegmenterFactory CreateSegmenterFactory(SpeechCaptureClientOptions captureOptions)
    {
        return new SpeechCaptureSegmenterFactory(
            new SpeechCaptureSegmenterOptionsFactory(
                Options.Create(captureOptions),
                Options.Create(new PcmSpeechCaptureSegmenterOptions
                {
                    SpeechStartConfirmation = TimeSpan.FromMilliseconds(40),
                    TailSilence = TimeSpan.FromMilliseconds(80),
                    MaxInitialSilence = TimeSpan.FromSeconds(5),
                })));
    }

    internal static async Task WaitUntilAsync(Func<bool> predicate, TimeSpan timeout)
    {
        using var cts = new CancellationTokenSource(timeout);

        while (!cts.IsCancellationRequested)
        {
            if (predicate())
            {
                return;
            }

            await Task.Delay(10, cts.Token).ConfigureAwait(false);
        }

        throw new TimeoutException("Condition was not met before the timeout elapsed.");
    }

    internal static (ControlledMicrophoneRecorder Recorder, Task StopEntered, TaskCompletionSource ContinueStop)
        CreateRecorderWithBlockedStop()
    {
        var stopEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var continueStop = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var recorder = new ControlledMicrophoneRecorder(beforeStopCompletesAsync: async () =>
        {
            stopEntered.TrySetResult();
            await continueStop.Task.ConfigureAwait(false);
        });
        return (recorder, stopEntered.Task, continueStop);
    }

    internal static Mock<IMicrophoneRecording> CreatePcmRecordingMock()
    {
        var recording = new Mock<IMicrophoneRecording>(MockBehavior.Strict);
        recording.SetupGet(candidate => candidate.Completion).Returns(Task.CompletedTask);
        recording.SetupGet(candidate => candidate.MimeType).Returns("audio/pcm");
        recording.SetupGet(candidate => candidate.Chunks).Returns(EmptyChunks());
        return recording;
    }

    internal static Mock<IMicrophoneRecorder> CreateRecorderMock(IMicrophoneRecording recording)
    {
        var recorder = new Mock<IMicrophoneRecorder>(MockBehavior.Strict);
        recorder
            .Setup(candidate => candidate.RequestAccessAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        recorder
            .Setup(candidate => candidate.StartAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(recording);
        return recorder;
    }

    internal static async IAsyncEnumerable<byte[]> EmptyChunks()
    {
        await Task.CompletedTask;
        yield break;
    }
}

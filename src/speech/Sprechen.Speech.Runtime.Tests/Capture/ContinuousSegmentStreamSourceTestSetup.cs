using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Sprechen.Speech.Runtime.Tests.Services;

namespace Sprechen.Speech.Runtime.Tests.Capture;

internal static class ContinuousSegmentStreamSourceTestSetup
{
    private const int SampleRateHz = InMemorySpeechSampleRing.SampleRateHz;
    private const int BytesPerSample = InMemorySpeechSampleRing.BytesPerSample;

    internal static ContinuousSegmentStreamSourceTestSession CreateSession(
        IMicrophoneRecorder recorder,
        TimeSpan idleTimeout,
        IBrowserDebugConsole? browserDebugConsole = null,
        TimeSpan? chunkLivenessTimeout = null)
    {
        var (source, lifecycle) = CreateSubject(recorder, idleTimeout, browserDebugConsole, chunkLivenessTimeout);
        return new(source, lifecycle);
    }

    internal static ValueTask BeginActivationListeningAsync(ContinuousSegmentStreamSource source)
        => source.BeginListeningAsync(SpeechCaptureMode.ActivationListening, CancellationToken.None);

    internal static (ContinuousSegmentStreamSource Source, SpeechCaptureLocalSessionLifecycle Lifecycle) CreateSubject(
        IMicrophoneRecorder recorder,
        TimeSpan idleTimeout,
        IBrowserDebugConsole? browserDebugConsole = null,
        TimeSpan? chunkLivenessTimeout = null)
    {
        var subject = CreateSubjectWithCoordinator(recorder, idleTimeout, browserDebugConsole, chunkLivenessTimeout);
        return (subject.Source, subject.Lifecycle);
    }

    internal static (
        ContinuousSegmentStreamSource Source,
        SpeechCaptureLocalSessionLifecycle Lifecycle,
        ActiveSegmentCoordinator Coordinator) CreateSubjectWithCoordinator(
        IMicrophoneRecorder recorder,
        TimeSpan idleTimeout,
        IBrowserDebugConsole? browserDebugConsole = null,
        TimeSpan? chunkLivenessTimeout = null)
        => CreateSubjectWithCoordinator(
            recorder,
            new SpeechCaptureClientOptions
            {
                LocalSessionIdleTimeout = idleTimeout,
                ChunkArrivalLivenessTimeout = chunkLivenessTimeout ?? TimeSpan.FromSeconds(3),
            },
            browserDebugConsole);

    internal static (
        ContinuousSegmentStreamSource Source,
        SpeechCaptureLocalSessionLifecycle Lifecycle,
        ActiveSegmentCoordinator Coordinator) CreateSubjectWithCoordinator(
        IMicrophoneRecorder recorder,
        SpeechCaptureClientOptions captureOptions,
        IBrowserDebugConsole? browserDebugConsole = null,
        ISpeechCaptureSilenceDebounceSettings? captureSettings = null,
        SpeechCaptureClientOptions? lifecycleOptions = null)
    {
        browserDebugConsole ??= new NoOpBrowserDebugConsole();
        var ring = new InMemorySpeechSampleRing(maxLookbackMs: 5_000);

        var segmenterFactory = CaptureLifecycleTestSetup.CreateSegmenterFactory(captureOptions);

        var activeCaptureCoordinator = ActiveCaptureCoordinatorTestFactory.Create(
            new NoOpUserSpeechBargeInHandler(),
            browserDebugConsole,
            segmenterFactory,
            ring,
            new StubMicGateState(isHardOff: false));
        var dispatcher = new SpeechCaptureChunkDispatcher(activeCaptureCoordinator);
        var sessionCoordinator = new SpeechCaptureSessionCoordinator(
            recorder,
            ring,
            new SpeechAudioMimeTypeResolver(),
            NullLogger<SpeechCaptureSessionCoordinator>.Instance);
        var lifecycle = new SpeechCaptureLocalSessionLifecycle(
            sessionCoordinator,
            dispatcher,
            Options.Create(lifecycleOptions ?? captureOptions));

        var settings = new Mock<ISpeechCaptureSilenceDebounceSettings>(MockBehavior.Strict);
        settings
            .Setup(owner => owner.GetSilenceDebounceMsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(80);

        var activeSegmentCoordinator = new ActiveSegmentCoordinator(
            segmenterFactory,
            ring,
            browserDebugConsole,
            Options.Create(captureOptions));

        var source = new ContinuousSegmentStreamSource(
            lifecycle,
            dispatcher,
            new AssistantPlaybackCoordinator(
                new RecordingPlaybackState(),
                new RecordingPlaybackState(),
                Options.Create(captureOptions),
                ring,
                browserDebugConsole,
                NullLogger<AssistantPlaybackCoordinator>.Instance),
            new SpeechCaptureSilenceDebounceResolver(
                captureSettings ?? settings.Object,
                NullLogger<SpeechCaptureSilenceDebounceResolver>.Instance),
            activeSegmentCoordinator,
            Options.Create(captureOptions));

        return (source, lifecycle, activeSegmentCoordinator);
    }

    internal static byte[] MakeSpeech(int ms)
    {
        var bytes = new byte[ms * SampleRateHz * BytesPerSample / 1000];
        for (var i = 0; i < bytes.Length; i++)
        {
            bytes[i] = 0x55;
        }

        return bytes;
    }

    internal static byte[] MakeSilence(int ms) => new byte[ms * SampleRateHz * BytesPerSample / 1000];

    internal static void PushSpeechWithTrailingSilence(ControlledMicrophoneRecorder recorder)
    {
        for (var index = 0; index < 10; index++)
        {
            recorder.PushChunk(MakeSpeech(20));
        }

        PushTrailingSilence(recorder);
    }

    internal static void PushTrailingSilence(ControlledMicrophoneRecorder recorder)
    {
        for (var index = 0; index < 60; index++)
        {
            recorder.PushChunk(MakeSilence(20));
        }
    }

    internal static async Task WaitUntilAsync(Func<bool> predicate, TimeSpan timeout)
    {
        using var cts = new CancellationTokenSource(timeout);
        while (!predicate())
        {
            await Task.Delay(TimeSpan.FromMilliseconds(10), cts.Token).ConfigureAwait(false);
        }
    }
}

internal sealed class ContinuousSegmentStreamSourceTestSession(
    ContinuousSegmentStreamSource source,
    SpeechCaptureLocalSessionLifecycle lifecycle) : IAsyncDisposable
{
    internal ContinuousSegmentStreamSource Source { get; } = source;

    public async ValueTask DisposeAsync()
    {
        try
        {
            await Source.DisposeAsync();
        }
        finally
        {
            await lifecycle.DisposeAsync();
        }
    }
}

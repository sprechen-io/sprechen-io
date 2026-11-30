using System.Buffers.Binary;
using Bunit;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Sprechen.Speech.App.ClientInfrastructure.Services;
using Sprechen.Speech.App.Contracts.Services;
using Sprechen.Speech.Runtime.Tests.TestDoubles;

namespace Sprechen.Speech.Runtime.Tests.Services;

internal static class SpeechCaptureClientTestSetup
{
    private const int SampleRateHz = 16_000;
    private const int BytesPerSample = 2;
    private const int ChunkDurationMs = 20;
    private const short SpeechSampleValue = 1000;

    internal static void ConfigureMicrophoneInterop(BunitJSInterop jsInterop)
    {
        jsInterop.Setup<MicrophoneAcquisitionDto>("micRecorder.acquire", _ => true).SetResult(new MicrophoneAcquisitionDto { SessionId = "1" });
        jsInterop.Setup<string>("micRecorder.connect", _ => true).SetResult("audio/pcm;rate=16000");
        jsInterop.SetupVoid("micRecorder.disconnect", _ => true).SetVoidResult();
    }

    internal static byte[] CreateSpeechChunkMs(int durationMs)
        => CreatePcmChunk(durationMs, SpeechSampleValue);

    internal static byte[] CreateSilenceChunkMs(int durationMs)
        => CreatePcmChunk(durationMs, sampleValue: 0);

    internal static void FeedSpeechChunks(ScriptedMicrophoneRecording recording, int count)
        => FeedPcmChunks(recording, count, SpeechSampleValue);

    internal static void FeedSilenceChunks(ScriptedMicrophoneRecording recording, int count)
        => FeedPcmChunks(recording, count, sampleValue: 0);

    internal static void FeedPcmChunks(ScriptedMicrophoneRecording recording, int count, short sampleValue)
    {
        for (var i = 0; i < count; i++)
        {
            recording.OnChunk(CreatePcmChunk(ChunkDurationMs, sampleValue));
        }
    }

    /// <summary>
    /// Speist für diese Testkonfiguration Stille über den modellierten Mindestwert hinaus ein.
    /// Die zusätzlichen 100 ms vermeiden einen Abschluss genau an der Grenze.
    /// </summary>
    internal static void FeedClosingSilence(ScriptedMicrophoneRecording recording, SpeechCaptureMode mode)
    {
        var required = (SpeechCaptureProfileCatalogReader.GetSilenceDebounceMs(mode) ?? 0) + 100;
        for (var fed = 0; fed < required; fed += 20)
        {
            recording.OnChunk(CreateSilenceChunkMs(20));
        }
    }

    internal static ScriptedMicrophoneRecording CreateInjectedRecording()
    {
        var recording = ScriptedMicrophoneRecording.Create(static (candidate, _) =>
        {
            candidate.OnStopped();
            return Task.CompletedTask;
        });
        recording.SetMimeType("audio/pcm;rate=16000");
        return recording;
    }

    internal static ScriptedMicrophoneRecording CreateInjectedRecording(BunitJSInterop jsInterop)
    {
        ConfigureMicrophoneInterop(jsInterop);
        return CreateInjectedRecording();
    }

    internal static byte[] CreatePcmChunk(int durationMs, short sampleValue)
    {
        var samples = durationMs * SampleRateHz / 1000;
        var buffer = new byte[samples * BytesPerSample];

        for (var i = 0; i < samples; i++)
        {
            var offset = i * BytesPerSample;
            BinaryPrimitives.WriteInt16LittleEndian(buffer.AsSpan(offset, BytesPerSample), sampleValue);
        }

        return buffer;
    }

    internal static Mock<IMicrophoneRecorder> CreateRecorder(ScriptedMicrophoneRecording recording)
    {
        var recorder = CreateRecorderWithAccessGranted();
        recorder.Setup(candidate => candidate.StartAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(recording);
        return recorder;
    }

    internal static Mock<IMicrophoneRecorder> CreateRecorderWithAccessGranted()
    {
        var recorder = new Mock<IMicrophoneRecorder>(MockBehavior.Strict);
        recorder.Setup(candidate => candidate.RequestAccessAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        return recorder;
    }

    internal static Mock<ISpeechCaptureSilenceDebounceSettings> CreateCaptureSettings()
    {
        var settings = new Mock<ISpeechCaptureSilenceDebounceSettings>(MockBehavior.Strict);
        settings
            .Setup(service => service.GetSilenceDebounceMsAsync(It.IsAny<CancellationToken>()))
            .Returns(new ValueTask<int>(20));
        return settings;
    }

    internal static Mock<IEarconPlaybackState> CreateIdleEarconPlaybackState()
    {
        var state = new Mock<IEarconPlaybackState>(MockBehavior.Strict);
        state.SetupGet(candidate => candidate.IsPlaying).Returns(false);
        state.Setup(candidate => candidate.IsPlayingOrRecentlyCompleted(It.IsAny<TimeSpan>())).Returns(false);
        return state;
    }

    internal static Mock<ITextToSpeechPlaybackState> CreateTextToSpeechPlaybackState(bool playing = false)
    {
        var state = new Mock<ITextToSpeechPlaybackState>(MockBehavior.Strict);
        state.SetupGet(candidate => candidate.IsPlaying).Returns(playing);
        state.Setup(candidate => candidate.IsPlayingOrRecentlyCompleted(It.IsAny<TimeSpan>())).Returns(playing);
        return state;
    }

    internal static async Task WaitUntilAsync(Func<bool> predicate, TimeSpan timeout)
    {
        using var cancellation = new CancellationTokenSource(timeout);
        while (!predicate())
        {
            await Task.Delay(TimeSpan.FromMilliseconds(10), cancellation.Token);
        }
    }

    internal static SpeechCaptureClient CreateClient(
        IMicrophoneRecorder microphoneRecorder,
        IUserSpeechBargeInHandler bargeInHandler,
        ITextToSpeechPlaybackState textToSpeechPlaybackState,
        IBrowserDebugConsole browserDebugConsole,
        CaptureClientTestOptions? options = null)
        => CreateClient(
            microphoneRecorder,
            bargeInHandler,
            CreateIdleEarconPlaybackState().Object,
            textToSpeechPlaybackState,
            CreateCaptureSettings().Object,
            browserDebugConsole,
            options);

    internal static SpeechCaptureClient CreateClient(
        IMicrophoneRecorder microphoneRecorder,
        IUserSpeechBargeInHandler bargeInHandler,
        IEarconPlaybackState earconPlaybackState,
        ITextToSpeechPlaybackState textToSpeechPlaybackState,
        ISpeechCaptureSilenceDebounceSettings speechCaptureSettings,
        IBrowserDebugConsole browserDebugConsole,
        CaptureClientTestOptions? options = null)
    {
        var effectiveCaptureOptions = options?.Capture ?? new SpeechCaptureClientOptions();
        var effectiveSegmenterOptions = options?.Segmenter ?? new PcmSpeechCaptureSegmenterOptions();

        // Beide Koordinatoren teilen denselben Ring, damit der erfasste Cursor auf die später gelesenen Daten zeigt.
        var ring = new InMemorySpeechSampleRing(maxLookbackMs: 5_000);
        var coordinator = new AssistantPlaybackCoordinator(
            earconPlaybackState,
            textToSpeechPlaybackState,
            Options.Create(effectiveCaptureOptions),
            ring,
            browserDebugConsole,
            NullLogger<AssistantPlaybackCoordinator>.Instance);
        var silenceDebounceResolver = new SpeechCaptureSilenceDebounceResolver(
            speechCaptureSettings,
            NullLogger<SpeechCaptureSilenceDebounceResolver>.Instance);
        var factory = ActiveCaptureCoordinatorTestFactory.CreateSegmenterFactory(effectiveCaptureOptions, effectiveSegmenterOptions);
        var sessionCoordinator = new SpeechCaptureSessionCoordinator(
            microphoneRecorder,
            ring,
            new SpeechAudioMimeTypeResolver(),
            NullLogger<SpeechCaptureSessionCoordinator>.Instance);
        var activeCaptureCoordinator = ActiveCaptureCoordinatorTestFactory.Create(
            bargeInHandler,
            browserDebugConsole,
            factory,
            ring,
            TestMicGateInfrastructure.NoOpState(),
            captureOptions: Options.Create(effectiveCaptureOptions));
        var dispatcher = new SpeechCaptureChunkDispatcher(activeCaptureCoordinator);
        var lifecycle = new SpeechCaptureLocalSessionLifecycle(
            sessionCoordinator,
            dispatcher,
            Options.Create(effectiveCaptureOptions));
        options?.OnLifecycleCreated?.Invoke(lifecycle);
        return new SpeechCaptureClient(
            coordinator,
            silenceDebounceResolver,
            lifecycle,
            activeCaptureCoordinator,
            Options.Create(effectiveCaptureOptions));
    }
}

internal sealed class CaptureClientTestOptions
{
    internal SpeechCaptureClientOptions? Capture { get; init; }

    internal PcmSpeechCaptureSegmenterOptions? Segmenter { get; init; }

    internal Action<SpeechCaptureLocalSessionLifecycle>? OnLifecycleCreated { get; init; }
}

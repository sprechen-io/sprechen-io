using Moq;
using static Sprechen.Speech.Runtime.Tests.Services.SpeechCaptureClientTestSetup;

namespace Sprechen.Speech.Runtime.Tests.Services;

internal static class ActiveCaptureCoordinatorTestSetup
{
    internal static async Task<InMemoryBrowserDebugConsole> CreateEnabledDebugConsoleAsync()
    {
        var browserDebugConsole = new InMemoryBrowserDebugConsole();
        await browserDebugConsole.SetEnabledAsync(true, CancellationToken.None);
        return browserDebugConsole;
    }

    internal static SpeechCaptureActiveCaptureCoordinator CreateCoordinator(
        InMemoryBrowserDebugConsole browserDebugConsole,
        out InMemorySpeechSampleRing ring)
    {
        return CreateCoordinator(browserDebugConsole, out ring, CreateFastSegmenterOptions());
    }

    internal static SpeechCaptureActiveCaptureCoordinator CreateCoordinator(
        InMemoryBrowserDebugConsole browserDebugConsole,
        out InMemorySpeechSampleRing ring,
        PcmSpeechCaptureSegmenterOptions segmenterOptions,
        TimeSpan? chunkLivenessTimeout = null)
    {
        var factory = ActiveCaptureCoordinatorTestFactory.CreateSegmenterFactory(
            new SpeechCaptureClientOptions(),
            segmenterOptions);
        ring = new InMemorySpeechSampleRing(maxLookbackMs: 5_000);
        return ActiveCaptureCoordinatorTestFactory.Create(
            new Mock<IUserSpeechBargeInHandler>(MockBehavior.Strict).Object,
            browserDebugConsole,
            factory,
            ring,
            TestMicGateInfrastructure.NoOpState(),
            captureOptions: Options.Create(new SpeechCaptureClientOptions
            {
                ChunkArrivalLivenessTimeout = chunkLivenessTimeout
                    ?? new SpeechCaptureClientOptions().ChunkArrivalLivenessTimeout
            }));
    }

    internal static PcmSpeechCaptureSegmenterOptions CreateFastSegmenterOptions()
    {
        return new PcmSpeechCaptureSegmenterOptions
        {
            SpeechStartConfirmation = TimeSpan.FromMilliseconds(40),
            TailSilence = TimeSpan.FromMilliseconds(20),
            MaxInitialSilence = TimeSpan.FromSeconds(10),
        };
    }

    internal static Task<CapturedSpeechAudio> StartListeningCapture(
        SpeechCaptureActiveCaptureCoordinator coordinator,
        CancellationToken cancellationToken)
    {
        return StartListeningCaptureWithInitialSilence(
            coordinator,
            initialSilenceTimeout: null,
            cancellationToken);
    }

    internal static Task<CapturedSpeechAudio> StartListeningCaptureWithInitialSilence(
        SpeechCaptureActiveCaptureCoordinator coordinator,
        TimeSpan? initialSilenceTimeout,
        CancellationToken cancellationToken)
    {
        return coordinator.CaptureAsync(
            SpeechAudioMimeType.Pcm,
            silenceDebounceMs: 20,
            SpeechCaptureStartContext.CleanListening,
            SpeechCaptureModeBehavior.For(SpeechCaptureMode.Listening),
            initialSilenceTimeout,
            cancellationToken);
    }

    internal static async Task CompleteListeningCaptureAsync(
        SpeechCaptureActiveCaptureCoordinator coordinator,
        InMemorySpeechSampleRing ring)
    {
        for (var i = 0; i < 2; i++)
        {
            await ProcessChunkAsync(coordinator, ring, CreateSpeechChunkMs(20));
        }

        await ProcessChunkAsync(coordinator, ring, CreateSilenceChunkMs(20));
    }

    internal static async Task ProcessChunkAsync(
        SpeechCaptureActiveCaptureCoordinator coordinator,
        InMemorySpeechSampleRing ring,
        byte[] chunk)
    {
        ring.WriteSamples(chunk);
        await coordinator.ProcessChunkAsync(chunk, CancellationToken.None);
    }

    internal static Task WaitForListeningCaptureArmedAsync(
        InMemoryBrowserDebugConsole browserDebugConsole,
        int expectedCount)
    {
        return WaitForEntryCountAsync(
            browserDebugConsole,
            "speech-capture: capture armed mode=Listening startContext=CleanListening",
            expectedCount);
    }

    private static async Task WaitForEntryCountAsync(
        InMemoryBrowserDebugConsole browserDebugConsole,
        string expectedEntry,
        int expectedCount)
    {
        var deadlineUtc = DateTimeOffset.UtcNow + TimeSpan.FromSeconds(1);

        while (DateTimeOffset.UtcNow < deadlineUtc)
        {
            if (browserDebugConsole.Entries.Count(entry => string.Equals(entry, expectedEntry, StringComparison.Ordinal)) >= expectedCount)
            {
                return;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(10));
        }

        throw new TimeoutException($"Browser debug entry was not observed {expectedCount} times within 1s: {expectedEntry}");
    }
}

using Moq;
using static Sprechen.Speech.Runtime.Tests.Services.SpeechCaptureClientTestSetup;

namespace Sprechen.Speech.Runtime.Tests.Services;

internal static class ActiveCaptureCoordinatorTestSetup
{
    internal const string CaptureTraceScope = "speech-capture";
    internal const string ListeningCaptureArmedMessage = "capture armed mode=Listening startContext=CleanListening";

    internal static SpeechCaptureActiveCaptureCoordinator CreateCoordinator(
        IBrowserDebugConsole browserDebugConsole,
        out InMemorySpeechSampleRing ring)
    {
        return CreateCoordinator(browserDebugConsole, out ring, CreateFastSegmenterOptions());
    }

    internal static SpeechCaptureActiveCaptureCoordinator CreateCoordinator(
        IBrowserDebugConsole browserDebugConsole,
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

    internal static SpeechCaptureActiveCaptureCoordinator CreateCoordinatorForCancellation(
        IMicGateState micGateState,
        out InMemorySpeechSampleRing ring)
    {
        ring = new InMemorySpeechSampleRing(maxLookbackMs: 5_000);
        var factory = ActiveCaptureCoordinatorTestFactory.CreateSegmenterFactory(
            new SpeechCaptureClientOptions(),
            new PcmSpeechCaptureSegmenterOptions
            {
                SpeechStartConfirmation = TimeSpan.FromMilliseconds(40),
                TailSilence = TimeSpan.FromMilliseconds(80),
                MaxInitialSilence = TimeSpan.FromSeconds(10),
            });
        return ActiveCaptureCoordinatorTestFactory.Create(
            new NoOpUserSpeechBargeInHandler(),
            new NoOpBrowserDebugConsole(),
            factory,
            ring,
            micGateState);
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
        CancellationToken cancellationToken,
        int silenceDebounceMs = 20)
    {
        return StartListeningCaptureWithInitialSilence(
            coordinator,
            initialSilenceTimeout: null,
            cancellationToken,
            silenceDebounceMs);
    }

    internal static Task<CapturedSpeechAudio> StartListeningCaptureWithInitialSilence(
        SpeechCaptureActiveCaptureCoordinator coordinator,
        TimeSpan? initialSilenceTimeout,
        CancellationToken cancellationToken,
        int silenceDebounceMs = 20)
    {
        return coordinator.CaptureAsync(
            SpeechAudioMimeType.Pcm,
            silenceDebounceMs,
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
            $"{CaptureTraceScope}: {ListeningCaptureArmedMessage}",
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

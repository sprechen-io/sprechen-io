using System.Buffers.Binary;
using Bunit;
using Moq;
using static Sprechen.Speech.Runtime.Tests.Services.ActiveCaptureCoordinatorTestSetup;
using static Sprechen.Speech.Runtime.Tests.Services.SpeechCaptureClientTestSetup;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(nameof(SpeechCaptureActiveCaptureTestCollection))]
public sealed class SpeechCaptureActiveCaptureOnsetTests : TestContext
{
    private const int BytesPerSample = 2;

    [Fact]
    public async Task CaptureAsync_WhenPromptInterruptionModeDetectsSpeech_TriggersBargeInHandlerOnce()
    {
        var bargeInHandler = new Mock<IUserSpeechBargeInHandler>(MockBehavior.Strict);
        bargeInHandler
            .Setup(handler => handler.OnSpeechCaptureStartingAsync(It.IsAny<CancellationToken>()))
            .Returns(ValueTask.CompletedTask);

        var browserDebugConsole = new InMemoryBrowserDebugConsole();
        await browserDebugConsole.SetEnabledAsync(true, CancellationToken.None);

        var optionsFactory = new SpeechCaptureSegmenterOptionsFactory(
            Options.Create(new SpeechCaptureClientOptions()),
            Options.Create(new PcmSpeechCaptureSegmenterOptions()));
        var factory = new SpeechCaptureSegmenterFactory(optionsFactory);
        var ring = new InMemorySpeechSampleRing(maxLookbackMs: 5_000);
        using var coordinator = ActiveCaptureCoordinatorTestFactory.Create(
            bargeInHandler.Object,
            browserDebugConsole,
            factory,
            ring,
            TestMicGateInfrastructure.NoOpState());
        var behavior = SpeechCaptureModeBehavior.For(SpeechCaptureMode.PromptInterruption);

        var captureTask = coordinator.CaptureAsync(
            SpeechAudioMimeType.Pcm,
            silenceDebounceMs: 20,
            SpeechCaptureStartContext.AssistantPlaybackActive,
            behavior,
            initialSilenceTimeout: null,
            CancellationToken.None);

        await browserDebugConsole.WaitForEntryAsync(
            "speech-capture: capture armed mode=PromptInterruption startContext=AssistantPlaybackActive",
            TimeSpan.FromSeconds(1));

        for (var i = 0; i < 8; i++)
        {
            await ProcessChunkAsync(coordinator, ring, CreatePcmChunk(20, sampleValue: 600));
        }

        for (var i = 0; i < 6; i++)
        {
            await ProcessChunkAsync(coordinator, ring, CreateSpeechChunkMs(20));
        }

        await ProcessChunkAsync(coordinator, ring, CreateSilenceChunkMs(20));

        var utterance = await captureTask;

        Assert.Equal(SpeechAudioMimeType.Pcm, utterance.MimeType);
        Assert.Contains(
            browserDebugConsole.Entries,
            entry => string.Equals(
                entry,
                "speech-capture: speech onset confirmed; requesting prompt interruption",
                StringComparison.Ordinal));
        bargeInHandler.Verify(
            handler => handler.OnSpeechCaptureStartingAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task CaptureAsync_WhenArmedWithSettleWindowCursor_ReplaysBacklogAnsweredDuringSettleDelay()
    {
        var browserDebugConsole = await InMemoryBrowserDebugConsole.CreateEnabledAsync();
        using var coordinator = CreateCoordinator(browserDebugConsole, out var ring);

        // Den Cursor vor den Testdaten erfassen, damit Capture anschließend bereits gepuffertes Audio liest.
        var settleCursor = coordinator.OpenLiveCaptureCursor();
        ring.WriteSamples(CreatePcmChunk(120, sampleValue: 1200));
        ring.WriteSamples(CreateSilenceChunkMs(80));

        var capture = coordinator.CaptureAsync(
            SpeechAudioMimeType.Pcm,
            silenceDebounceMs: 20,
            SpeechCaptureStartContext.CleanListening,
            SpeechCaptureModeBehavior.For(SpeechCaptureMode.Listening),
            initialSilenceTimeout: null,
            startCursor: settleCursor,
            CancellationToken.None);

        var utterance = await capture.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.NotEmpty(utterance.Chunks);
        Assert.Equal(
            1200,
            BinaryPrimitives.ReadInt16LittleEndian(utterance.Chunks[0].AsSpan(0, BytesPerSample)));
    }

    [Fact]
    public async Task CaptureAsync_WhenSettleWindowBacklogLeadsWithLeakageEcho_DoesNotFalseStartOnEcho()
    {
        var browserDebugConsole = await InMemoryBrowserDebugConsole.CreateEnabledAsync();
        using var coordinator = CreateCoordinator(
            browserDebugConsole,
            out var ring,
            new PcmSpeechCaptureSegmenterOptions
            {
                SpeechStartConfirmation = TimeSpan.FromMilliseconds(40),
                TailSilence = TimeSpan.FromMilliseconds(20),
                MaxInitialSilence = TimeSpan.FromMilliseconds(200),
            });

        var settleCursor = coordinator.OpenLiveCaptureCursor();

        // Die niedrigere Testamplitude darf auch beim Lesen aus dem Vorlauf keinen Sprachbeginn auslösen.
        for (var i = 0; i < 12; i++)
        {
            ring.WriteSamples(CreatePcmChunk(20, sampleValue: 600));
        }

        var capture = coordinator.CaptureAsync(
            SpeechAudioMimeType.Pcm,
            silenceDebounceMs: 20,
            SpeechCaptureStartContext.AssistantPlaybackRecentlySettledIdle,
            SpeechCaptureModeBehavior.For(SpeechCaptureMode.Listening),
            initialSilenceTimeout: TimeSpan.FromMilliseconds(200),
            startCursor: settleCursor,
            CancellationToken.None);

        await Assert.ThrowsAsync<NoSpeechDetectedException>(() => capture.WaitAsync(TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public async Task CaptureAsync_WhenSettleWindowBacklogCarriesGenuineAnswerUnderLeakageGuard_CapturesIt()
    {
        var browserDebugConsole = await InMemoryBrowserDebugConsole.CreateEnabledAsync();
        using var coordinator = CreateCoordinator(browserDebugConsole, out var ring);

        var settleCursor = coordinator.OpenLiveCaptureCursor();

        // Nach den niedrigeren Blöcken muss die höhere Testamplitude im gepufferten Audio erfasst werden.
        for (var i = 0; i < 4; i++)
        {
            ring.WriteSamples(CreatePcmChunk(20, sampleValue: 600));
        }

        for (var i = 0; i < 16; i++)
        {
            ring.WriteSamples(CreatePcmChunk(20, sampleValue: 1400));
        }

        ring.WriteSamples(CreateSilenceChunkMs(80));

        var capture = coordinator.CaptureAsync(
            SpeechAudioMimeType.Pcm,
            silenceDebounceMs: 20,
            SpeechCaptureStartContext.AssistantPlaybackRecentlySettledIdle,
            SpeechCaptureModeBehavior.For(SpeechCaptureMode.Listening),
            initialSilenceTimeout: TimeSpan.FromMilliseconds(400),
            startCursor: settleCursor,
            CancellationToken.None);

        var utterance = await capture.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.NotEmpty(utterance.Chunks);
        Assert.Contains(
            utterance.Chunks,
            chunk => BinaryPrimitives.ReadInt16LittleEndian(chunk.AsSpan(0, BytesPerSample)) == 1400);
    }
}

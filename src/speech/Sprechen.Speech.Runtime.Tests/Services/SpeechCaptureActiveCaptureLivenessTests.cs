using Bunit;
using static Sprechen.Speech.Runtime.Tests.Services.ActiveCaptureCoordinatorTestSetup;
using static Sprechen.Speech.Runtime.Tests.Services.SpeechCaptureClientTestSetup;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(nameof(SpeechCaptureActiveCaptureTestCollection))]
public sealed class SpeechCaptureActiveCaptureLivenessTests : TestContext
{
    [Fact]
    public async Task CaptureAsync_WhenNoChunkEverArrives_FailsWithStallAfterLivenessWindow()
    {
        var browserDebugConsole = new InMemoryBrowserDebugConsole();
        using var coordinator = CreateCoordinator(
            browserDebugConsole,
            out _,
            CreateFastSegmenterOptions(),
            TimeSpan.FromMilliseconds(200));

        var capture = StartListeningCaptureWithInitialSilence(
            coordinator,
            TimeSpan.FromSeconds(30),
            CancellationToken.None);

        await Assert.ThrowsAsync<SpeechCaptureStreamStalledException>(
            () => capture.WaitAsync(TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public async Task CaptureAsync_WhenChunksStopMidUtterance_FailsWithStallAfterLivenessWindow()
    {
        var browserDebugConsole = new InMemoryBrowserDebugConsole();
        using var coordinator = CreateCoordinator(
            browserDebugConsole,
            out var ring,
            CreateFastSegmenterOptions(),
            TimeSpan.FromMilliseconds(200));
        var capture = StartListeningCapture(coordinator, CancellationToken.None);

        for (var i = 0; i < 8; i++)
        {
            await ProcessChunkAsync(coordinator, ring, CreateSpeechChunkMs(20));
        }

        await Assert.ThrowsAsync<SpeechCaptureStreamStalledException>(
            () => capture.WaitAsync(TimeSpan.FromSeconds(5)));
    }
}

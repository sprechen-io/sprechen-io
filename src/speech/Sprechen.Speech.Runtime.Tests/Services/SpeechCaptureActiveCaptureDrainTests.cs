using Bunit;
using static Sprechen.Speech.Runtime.Tests.Services.ActiveCaptureCoordinatorTestSetup;
using static Sprechen.Speech.Runtime.Tests.Services.SpeechCaptureClientTestSetup;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(nameof(SpeechCaptureActiveCaptureTestCollection))]
public sealed class SpeechCaptureActiveCaptureDrainTests : TestContext
{
    [Fact]
    public async Task CancelActiveCapture_WhenDrainHasPartialAudio_CompletesWithPartialAudio()
    {
        var browserDebugConsole = await InMemoryBrowserDebugConsole.CreateEnabledAsync();
        using var coordinator = CreateCoordinator(browserDebugConsole, out var ring);

        var capture = StartListeningCapture(coordinator, cancellationToken: CancellationToken.None);
        await WaitForListeningCaptureArmedAsync(browserDebugConsole, expectedCount: 1);

        for (var i = 0; i < 2; i++)
        {
            await ProcessChunkAsync(coordinator, ring, CreateSpeechChunkMs(20));
        }

        coordinator.CancelActiveCapture(CaptureCancellationKind.Drain, CancellationToken.None);

        var utterance = await capture.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.NotEmpty(utterance.Chunks);
        Assert.True(utterance.Chunks.Sum(chunk => chunk.Length) > 0);
    }

    [Fact]
    public async Task CancelActiveCapture_WhenDrainHasNoPartialAudio_CancelsCapture()
    {
        var browserDebugConsole = await InMemoryBrowserDebugConsole.CreateEnabledAsync();
        using var coordinator = CreateCoordinator(browserDebugConsole, out _);
        using var cancellation = new CancellationTokenSource();

        var capture = StartListeningCapture(coordinator, cancellationToken: CancellationToken.None);
        await WaitForListeningCaptureArmedAsync(browserDebugConsole, expectedCount: 1);

        await cancellation.CancelAsync();
        coordinator.CancelActiveCapture(CaptureCancellationKind.Drain, cancellation.Token);

        await Assert.ThrowsAsync<TaskCanceledException>(() => capture.WaitAsync(TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public async Task FailOrCancelActiveCapture_WhenNoCaptureIsArmed_IsExplicitNoOp()
    {
        var browserDebugConsole = await InMemoryBrowserDebugConsole.CreateEnabledAsync();
        using var coordinator = CreateCoordinator(browserDebugConsole, out var ring);

        coordinator.CancelActiveCapture(CaptureCancellationKind.Abort, CancellationToken.None);
        coordinator.CancelActiveCapture(CaptureCancellationKind.Drain, CancellationToken.None);
        coordinator.FailActiveCapture(new InvalidOperationException("ignored without an active capture"));
        await ProcessChunkAsync(coordinator, ring, CreateSpeechChunkMs(20));

        var capture = StartListeningCapture(coordinator, cancellationToken: CancellationToken.None);
        await WaitForListeningCaptureArmedAsync(browserDebugConsole, expectedCount: 1);
        await CompleteListeningCaptureAsync(coordinator, ring);

        var utterance = await capture.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.NotEmpty(utterance.Chunks);
    }
}

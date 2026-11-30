using Sprechen.Speech.Runtime.Tests.TestDoubles;
using static Sprechen.Speech.Runtime.Tests.Services.ActiveCaptureCoordinatorTestSetup;

namespace Sprechen.Speech.Runtime.Tests.Services;

/// <summary>
/// Prüft, dass Capture bei gesperrtem MicGate wartet und durch den CancellationToken abgebrochen
/// werden kann. Ein offenes Gate wird ebenfalls mit anschließendem Abbruch geprüft.
/// </summary>
public sealed class MicGatePerRecordAsyncEnforcementTests
{
    [Fact]
    public async Task CaptureAsync_WhileTheAssistantSpeaks_WaitsInsteadOfEndingTheTurn()
    {
        var hardOffGate = new StubMicGateState(isHardOff: true);
        var coordinator = CreateCoordinatorForCancellation(hardOffGate, out _);
        using var cts = new CancellationTokenSource();

        var capture = StartListeningCapture(coordinator, cts.Token, silenceDebounceMs: 1_000);

        await Task.Delay(50);
        Assert.False(capture.IsCompleted, "a speaking assistant must not end the turn");

        // Die Freigabe nach dem Wiedergabeende simulieren.
        hardOffGate.Open();
        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => capture);
    }

    [Fact]
    public async Task CaptureAsync_WhenTheTurnIsCancelledWhileSpeaking_DoesNotHang()
    {
        var coordinator = CreateCoordinatorForCancellation(new StubMicGateState(isHardOff: true), out _);
        using var cts = new CancellationTokenSource();

        var capture = StartListeningCapture(coordinator, cts.Token, silenceDebounceMs: 1_000);

        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => capture.WaitAsync(TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public async Task CaptureAsync_WhenMicGateIsNotHardOff_ProceedsNormally()
    {
        var coordinator = CreateCoordinatorForCancellation(new StubMicGateState(isHardOff: false), out _);
        using var cts = new CancellationTokenSource();
        var captureTask = StartListeningCapture(coordinator, cts.Token, silenceDebounceMs: 1_000);

        // Dem Coordinator kurz Zeit geben und den sonst weiterlaufenden Capture anschließend abbrechen.
        await Task.Delay(50);
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => captureTask);
    }
}

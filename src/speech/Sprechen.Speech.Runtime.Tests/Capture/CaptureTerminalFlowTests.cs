using Microsoft.Extensions.Logging.Abstractions;
using Sprechen.Speech.Runtime.Tests.Services;
using static Sprechen.Speech.Runtime.Tests.Capture.CaptureTerminalTestSetup;
using static Sprechen.Speech.Runtime.Tests.Services.ActiveCaptureCoordinatorTestSetup;
using static Sprechen.Speech.Runtime.Tests.Services.PcmSpeechCaptureSegmenterTestSignals;

namespace Sprechen.Speech.Runtime.Tests.Capture;

[Collection(nameof(CaptureTerminalParityTests))]
public sealed class CaptureTerminalFlowTests
{
    [Fact]
    public void CaptureTerminalFlow_ReadsTheWindowObservationsBeforeDisposingIt()
    {
        var browserDebugConsole = new InMemoryBrowserDebugConsole();
        using var terminalFlow = new CaptureTerminalFlow(
            new ActiveCaptureTrace(browserDebugConsole, NullLogger<CaptureTerminalParityTests>.Instance));
        var window = new RecordingArmedCaptureWindow();
        var cleared = 0;

        terminalFlow.Release(window, _ => cleared++);

        Assert.Equal(
            new[] { "MaxAmplitudeObserved", "ObservedFrameCount", "EstimatedFloor", "AppliedOnsetThreshold", "Dispose" },
            window.Calls);
        Assert.Equal(1, cleared);
    }

    [Fact]
    public async Task CaptureTerminalFlow_RejectsNullBodyWindowAndClearCallback()
    {
        var browserDebugConsole = new InMemoryBrowserDebugConsole();
        using var terminalFlow = new CaptureTerminalFlow(
            new ActiveCaptureTrace(browserDebugConsole, NullLogger<CaptureTerminalParityTests>.Instance));

        Assert.Throws<ArgumentNullException>(() => new CaptureTerminalFlow(null!));
        await Assert.ThrowsAsync<ArgumentNullException>(
            () => terminalFlow.RunAsync(null!, CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentNullException>(
            async () => await terminalFlow.CompleteAsync(null!, new CapturedSpeechAudio(SpeechAudioMimeType.Pcm, [])));
        Assert.Throws<ArgumentNullException>(
            () => terminalFlow.Release(new RecordingArmedCaptureWindow(), null!));
    }

    [Fact]
    public void BothSlotTypes_AreArmedCaptureWindows()
    {
        Assert.True(typeof(IArmedCaptureWindow).IsAssignableFrom(typeof(ActiveCaptureSlot)));
        Assert.True(typeof(IArmedCaptureWindow).IsAssignableFrom(typeof(ActiveSegmentSlot)));
    }

    [Fact]
    public async Task SingleAttemptCapture_OnNoSpeech_ReportsThePeakOfItsWindow()
    {
        // Der Spitzenpegel bleibt im Bericht nur erhalten, wenn das Fenster vor der Entsorgung gelesen wird.
        var reporter = new CapturingReporter();
        var browserDebugConsole = await InMemoryBrowserDebugConsole.CreateEnabledAsync();
        using var coordinator = CreateSingleAttemptCoordinator(browserDebugConsole, reporter, out var ring);

        var capture = StartSingleAttemptCapture(coordinator, CancellationToken.None);
        await browserDebugConsole.WaitForEntryAsync(ArmedTrace, TerminalWait);

        for (var i = 0; i < 8; i++)
        {
            var chunk = CreatePcmChunk(20, sampleValue: 1000);
            await ProcessChunkAsync(coordinator, ring, chunk);
        }

        coordinator.FailActiveCapture(new NoSpeechDetectedException());
        Assert.Equal(nameof(NoSpeechDetectedException), await ObserveTerminalAsync(capture));

        var report = Assert.Single(reporter.Reports);
        Assert.Equal("no_speech", report.Outcome);
        Assert.True(report.PeakAmplitude > 0, "Expected the report to carry the peak of its own window.");
        Assert.NotNull(report.Window);
        Assert.True(report.Window.ObservedFrames > 0, "Expected the report to carry the frames of its own window.");
    }
}

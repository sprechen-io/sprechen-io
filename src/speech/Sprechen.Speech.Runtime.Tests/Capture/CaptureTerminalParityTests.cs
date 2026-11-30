using Sprechen.Speech.Runtime.Tests.Services;
using static Sprechen.Speech.Runtime.Tests.Capture.CaptureTerminalTestSetup;
using static Sprechen.Speech.Runtime.Tests.Services.ActiveCaptureCoordinatorTestSetup;

namespace Sprechen.Speech.Runtime.Tests.Capture;

/// <summary>
/// Prüft die Abschlussspur beider Aufnahmekoordinatoren für dieselben Abschlussereignisse.
/// </summary>
[Collection(nameof(CaptureTerminalParityTests))]
public sealed class CaptureTerminalParityTests
{
    private const string StartTrace =
        "speech-capture: record start mode=ActivationListening silenceDebounceMs=20 "
        + "startContext=CleanListening bargeInEnabled=False";

    [Theory]
    [InlineData(CaptureTerminalProbe.NoSpeech, "speech-capture: record no-speech-detected")]
    [InlineData(CaptureTerminalProbe.Failure, "speech-capture: record failed InvalidOperationException: probe")]
    [InlineData(CaptureTerminalProbe.Cancellation, "speech-capture: record canceled by caller")]
    public async Task BothCapturePaths_OnTheSameTerminalInput_WriteTheSameTraceLine(
        CaptureTerminalProbe probe,
        string expectedTerminalTrace)
    {
        var singleAttempt = await RunSingleAttemptAsync(probe);
        var segment = await RunSegmentAsync(probe);

        // Beide Seiten gegen dieselbe erwartete Folge, nicht nur gegeneinander: zwei gleich
        // abweichende Wege wären sonst weiterhin gleich.
        var expected = new[] { StartTrace, ArmedTrace, expectedTerminalTrace };

        Assert.Equal(expected, singleAttempt.Entries);
        Assert.Equal(expected, segment.Entries);
        Assert.Equal(singleAttempt.TerminalKind, segment.TerminalKind);
    }

    [Fact]
    public async Task SegmentCapture_WhenTheStreamStalls_WritesAFailureTrace()
    {
        // Auch ein ausgebliebener Audiostrom muss eine Fehlermeldung in der Diagnosespur erzeugen.
        var browserDebugConsole = await InMemoryBrowserDebugConsole.CreateEnabledAsync();
        using var coordinator = CreateSegmentCoordinator(
            browserDebugConsole,
            TimeSpan.FromMilliseconds(200),
            out _);
        coordinator.ResetToLiveEdge();

        var capture = StartSegmentCapture(coordinator, CancellationToken.None);
        var terminal = await ObserveTerminalAsync(capture);

        Assert.Equal(nameof(SpeechCaptureStreamStalledException), terminal);
        Assert.Contains(
            "speech-capture: record failed SpeechCaptureStreamStalledException: ",
            browserDebugConsole.Entries.Last(),
            StringComparison.Ordinal);
    }

    private static async Task<CaptureTerminalObservation> RunSingleAttemptAsync(CaptureTerminalProbe probe)
    {
        var browserDebugConsole = await InMemoryBrowserDebugConsole.CreateEnabledAsync();
        using var coordinator = CreateSingleAttemptCoordinator(browserDebugConsole, new CapturingReporter(), out _);
        using var cancellation = new CancellationTokenSource();

        var capture = StartSingleAttemptCapture(coordinator, cancellation.Token);
        await browserDebugConsole.WaitForEntryAsync(ArmedTrace, TerminalWait);
        await TriggerTerminalAsync(probe, cancellation, coordinator.FailActiveCapture);

        return new CaptureTerminalObservation(
            await ObserveTerminalAsync(capture),
            browserDebugConsole.Entries);
    }

    private static async Task<CaptureTerminalObservation> RunSegmentAsync(CaptureTerminalProbe probe)
    {
        var browserDebugConsole = await InMemoryBrowserDebugConsole.CreateEnabledAsync();
        using var coordinator = CreateSegmentCoordinator(browserDebugConsole, PatientLivenessWindow, out _);
        coordinator.ResetToLiveEdge();
        using var cancellation = new CancellationTokenSource();

        var capture = StartSegmentCapture(coordinator, cancellation.Token);
        await browserDebugConsole.WaitForEntryAsync(ArmedTrace, TerminalWait);
        await TriggerTerminalAsync(probe, cancellation, coordinator.FailActiveCapture);

        return new CaptureTerminalObservation(
            await ObserveTerminalAsync(capture),
            browserDebugConsole.Entries);
    }

    private static async Task TriggerTerminalAsync(
        CaptureTerminalProbe probe,
        CancellationTokenSource cancellation,
        Action<Exception> failActiveCapture)
    {
        switch (probe)
        {
            case CaptureTerminalProbe.NoSpeech:
                failActiveCapture(new NoSpeechDetectedException());
                break;
            case CaptureTerminalProbe.Failure:
                failActiveCapture(new InvalidOperationException("probe"));
                break;
            default:
                await cancellation.CancelAsync();
                break;
        }
    }
}

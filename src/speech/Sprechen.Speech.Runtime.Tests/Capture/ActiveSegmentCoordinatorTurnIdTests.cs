namespace Sprechen.Speech.Runtime.Tests.Capture;

public sealed class ActiveSegmentCoordinatorTurnIdTests
{
    private const string ArmedTrace = "speech-capture: capture armed mode=ActivationListening startContext=CleanListening";

    [Fact]
    public async Task CaptureNextSegmentAsync_WhenSpeechCompletes_SegmentCarriesTheTurnIdOfItsArming()
    {
        // Auch ohne Diagnosebericht braucht das Segment die beim Aufnahmebeginn erzeugte Kennung,
        // damit es der folgenden Erkennungsanfrage zugeordnet werden kann.
        var browserDebugConsole = new InMemoryBrowserDebugConsole();
        await browserDebugConsole.SetEnabledAsync(true, CancellationToken.None);
        using var setup = new ActiveSegmentCoordinatorTestSetup(TimeSpan.FromSeconds(30), browserDebugConsole);
        setup.Coordinator.ResetToLiveEdge();

        var firstCapture = setup.StartCapture();
        await browserDebugConsole.WaitForEntryAsync(ArmedTrace, TimeSpan.FromSeconds(1));
        // Das Testsignal überschreitet Bestätigungsdauer und Stillefrist des Modellprofils.
        await setup.ProcessChunksAsync(count: 20, sampleValue: 1000);
        await setup.ProcessChunksAsync(count: 80, sampleValue: 0);
        var firstSegment = await firstCapture.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.False(string.IsNullOrWhiteSpace(firstSegment.TurnId));

        var secondCapture = setup.StartCapture();
        await WaitForEntryCountAsync(browserDebugConsole, expectedCount: 2);
        await setup.ProcessChunksAsync(count: 20, sampleValue: 1000);
        await setup.ProcessChunksAsync(count: 80, sampleValue: 0);
        var secondSegment = await secondCapture.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.NotEqual(firstSegment.TurnId, secondSegment.TurnId);
    }

    private static async Task WaitForEntryCountAsync(InMemoryBrowserDebugConsole browserDebugConsole, int expectedCount)
    {
        var deadlineUtc = DateTimeOffset.UtcNow + TimeSpan.FromSeconds(1);

        while (DateTimeOffset.UtcNow < deadlineUtc)
        {
            if (browserDebugConsole.Entries.Count(entry => string.Equals(entry, ArmedTrace, StringComparison.Ordinal)) >= expectedCount)
            {
                return;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(10));
        }

        throw new TimeoutException($"Browser debug entry was not observed {expectedCount} times within 1s: {ArmedTrace}");
    }
}

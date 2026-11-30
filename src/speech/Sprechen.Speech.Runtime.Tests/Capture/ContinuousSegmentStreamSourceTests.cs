using static Sprechen.Speech.Runtime.Tests.Capture.ContinuousSegmentStreamSourceTestSetup;

namespace Sprechen.Speech.Runtime.Tests.Capture;

[Collection(nameof(ContinuousSegmentStreamSourceTests))]
public sealed class ContinuousSegmentStreamSourceTests
{
    [Fact]
    public async Task CaptureNextSegmentAsync_PreservesBufferedSpeechThatArrivedBeforeSegmentArming()
    {
        var recorder = new ControlledMicrophoneRecorder();
        var (source, lifecycle) = CreateSubject(recorder, TimeSpan.FromSeconds(1));

        await using var cleanup = new AsyncCleanup(() => lifecycle.DisposeAsync());
        await using var sourceCleanup = new AsyncCleanup(() => source.DisposeAsync());

        await source.BeginListeningAsync(SpeechCaptureMode.ActivationListening, CancellationToken.None);

        recorder.PushChunk(MakeSpeech(200));
        await Task.Delay(50);

        var captureTask = source.CaptureNextSegmentAsync(CancellationToken.None);

        // Die Aktivierung verwendet mindestens die modellierte Stillefrist.
        // Das Signal enthält längere Abschlussstille, damit hier ein fertiges Segment entsteht.
        for (var i = 0; i < 60; i++)
        {
            recorder.PushChunk(MakeSilence(20));
        }

        var captured = await captureTask.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.NotEmpty(captured.Chunks);
        Assert.True(captured.Chunks.Sum(chunk => chunk.Length) >= MakeSpeech(200).Length);
        Assert.Contains(captured.Chunks.SelectMany(chunk => chunk), sample => sample != 0);
        Assert.Equal(1, recorder.StartCallCount);

        await source.StopListeningAsync(CancellationToken.None);
    }

    [Fact]
    public async Task CaptureNextSegmentAsync_EmitsStableModeAwareTraceAfterContinuousSlotIsArmed()
    {
        var recorder = new ControlledMicrophoneRecorder();
        var browserDebugConsole = new InMemoryBrowserDebugConsole();
        await browserDebugConsole.SetEnabledAsync(true, CancellationToken.None);
        var (source, lifecycle) = CreateSubject(
            recorder,
            TimeSpan.FromSeconds(1),
            browserDebugConsole);

        await using var cleanup = new AsyncCleanup(() => lifecycle.DisposeAsync());
        await using var sourceCleanup = new AsyncCleanup(() => source.DisposeAsync());

        await source.BeginListeningAsync(SpeechCaptureMode.ActivationListening, CancellationToken.None);

        var captureTask = source.CaptureNextSegmentAsync(CancellationToken.None);
        const string startTrace =
            "speech-capture: record start mode=ActivationListening silenceDebounceMs=900 startContext=CleanListening bargeInEnabled=False";
        const string armedTrace =
            "speech-capture: capture armed mode=ActivationListening startContext=CleanListening";
        await browserDebugConsole.WaitForEntryAsync(armedTrace, TimeSpan.FromSeconds(1));

        for (var i = 0; i < 10; i++)
        {
            recorder.PushChunk(MakeSpeech(20));
        }

        for (var i = 0; i < 60; i++)
        {
            recorder.PushChunk(MakeSilence(20));
        }

        await captureTask.WaitAsync(TimeSpan.FromSeconds(5));

        var entries = browserDebugConsole.Entries.ToArray();
        var startIndex = Array.IndexOf(entries, startTrace);
        var armedIndex = Array.IndexOf(entries, armedTrace);
        var completeIndex = Array.FindIndex(
            entries,
            entry => entry.StartsWith("speech-capture: record complete ", StringComparison.Ordinal));
        Assert.True(startIndex >= 0, $"Missing stable mode-aware start trace: {startTrace}");
        Assert.True(armedIndex > startIndex, "The armed trace must follow the start trace.");
        Assert.True(completeIndex > armedIndex, "The structured completion trace must follow the armed trace.");
    }
}

using static Sprechen.Speech.Runtime.Tests.Capture.CaptureLifecycleTestSetup;

namespace Sprechen.Speech.Runtime.Tests.Capture;

public sealed class SpeechCaptureLocalSessionChunkSourceFactoryTests
{
    [Fact]
    public async Task CreateAsync_ReusesWarmSessionBetweenSequentialChunkSources_AndIdlesDownAfterLastRelease()
    {
        await using var setup = new LocalCaptureChunkSourceTestSetup(TimeSpan.FromSeconds(1));
        var recorder = setup.Recorder;

        await using (var firstSource = await setup.Factory.CreateAsync(CancellationToken.None))
        {
            await firstSource.StopAsync(CancellationToken.None);
        }

        Assert.Equal(1, recorder.StartCallCount);
        Assert.Equal(0, recorder.StopCallCount);

        await using (var secondSource = await setup.Factory.CreateAsync(CancellationToken.None))
        {
            await secondSource.StopAsync(CancellationToken.None);
        }

        Assert.Equal(1, recorder.StartCallCount);
        await WaitUntilAsync(() => recorder.StopCallCount == 1, TimeSpan.FromSeconds(5));
        Assert.Equal(1, recorder.RequestAccessCallCount);
    }

    [Fact]
    public async Task CancelActiveCapture_CompletesChunkEnumeration()
    {
        await using var setup = new LocalCaptureChunkSourceTestSetup(TimeSpan.FromSeconds(1));
        await using var source = (SpeechCaptureLocalSessionChunkSource)await setup.Factory.CreateAsync(CancellationToken.None);

        var chunksTask = ReadAllChunksAsync(source.Chunks);

        setup.Dispatcher.CancelActiveCaptures(CaptureCancellationKind.Abort, CancellationToken.None);

        var chunks = await chunksTask.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Empty(chunks);
    }

    [Fact]
    public async Task FailActiveCapture_CompletesChunkEnumerationWithFailure()
    {
        await using var setup = new LocalCaptureChunkSourceTestSetup(TimeSpan.FromSeconds(1));
        await using var source = (SpeechCaptureLocalSessionChunkSource)await setup.Factory.CreateAsync(CancellationToken.None);

        var chunksTask = ReadAllChunksAsync(source.Chunks);
        var failure = new InvalidOperationException("microphone session failed");

        setup.Dispatcher.FailActiveConsumers(failure);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => chunksTask.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Same(failure, exception);
    }

    private static async Task<List<byte[]>> ReadAllChunksAsync(IAsyncEnumerable<byte[]> chunks)
    {
        var result = new List<byte[]>();

        await foreach (var chunk in chunks)
        {
            result.Add(chunk);
        }

        return result;
    }
}

using MicroSharp;
using MicroSharp.Browser;
using Microsoft.Extensions.Logging.Abstractions;
using static Sprechen.Speech.Runtime.Tests.Services.PackageMicrophonePcm;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(nameof(PackageMicrophoneCaptureIntegrationTests))]
public sealed class PackageMicrophoneCaptureIntegrationTests
{
    [Fact]
    public async Task SyntheticPcmReachesTheRingAndSegmenter_StopRestartsAndRelease()
    {
        var js = new PackageMicrophoneJsRuntime();
        var recorder = MicrophoneTestRecorder.Create(js);
        await using var recording = await recorder.StartAsync(CancellationToken.None);
        var typed = Assert.IsType<MicrophoneRecording>(recording);
        var session = js.StartedSessions.Single();

        Assert.Equal("audio/pcm;rate=16000", typed.MimeType);
        Assert.DoesNotContain(js.Calls, call => call.StartsWith("micRecorder", StringComparison.Ordinal));
        Assert.Contains("acquire", js.Calls);
        Assert.Contains("start", js.Calls);
        Assert.Equal(true, js.LastAcquirePreference("echoCancellation"));
        Assert.Equal(true, js.LastAcquirePreference("noiseSuppression"));
        Assert.Equal(true, js.LastAcquirePreference("autoGainControl"));
        Assert.Equal(true, js.LastAcquirePreference("keepAudioContextAlive"));

        for (var i = 0; i < 60; i++)
        {
            session.OnPcmChunk(LoudChunk());
        }

        Assert.Equal(10, typed.CaptureDroppedChunkCount);

        var ring = new InMemorySpeechSampleRing(5_000);
        var segmenter = new PcmSpeechCaptureSegmenter(
            SpeechAudioMimeType.Pcm,
            silenceDebounceMs: 3_000,
            new PcmSpeechCaptureSegmenterOptions());
        var speechStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Exception? sessionFailure = null;
        var pump = new SpeechCaptureSessionPump(ring, NullLogger.Instance);
        var pumpTask = pump.RunAsync(
            recording,
            (chunk, _) =>
            {
                if (chunk.Length != 640)
                {
                    throw new InvalidOperationException($"Unexpected chunk length {chunk.Length}.");
                }

                if (segmenter.ProcessChunk(chunk).SpeechStarted)
                {
                    speechStarted.TrySetResult();
                }

                return Task.CompletedTask;
            },
            failure => sessionFailure = failure,
            CancellationToken.None);

        var confirmed = await Task.WhenAny(speechStarted.Task, Task.Delay(TimeSpan.FromSeconds(5)));
        Assert.Same(speechStarted.Task, confirmed);
        await recorder.StopAsync(CancellationToken.None);
        await pumpTask.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.IsType<SpeechCaptureSessionEndedException>(sessionFailure);
        Assert.True(ring.WriteByteIndex > 0);
        var read = new byte[640];
        var count = ring.Read(ring.OpenCursor(SampleCursorOrigin.Earliest), read);
        Assert.Equal(640, count);
        Assert.Contains(read, value => value != 0);
        Assert.Equal(1, js.Calls.Count(call => call == "disconnect"));
        Assert.DoesNotContain("release", js.Calls);

        await using var restarted = await recorder.StartAsync(CancellationToken.None);
        Assert.Equal(typed.MimeType, restarted.MimeType);
        Assert.Equal(2, js.Calls.Count(call => call == "start"));
        Assert.Equal(1, js.Calls.Count(call => call == "acquire"));
        Assert.Contains("isLive", js.Calls);
        Assert.DoesNotContain("release", js.Calls);

        var disconnectsBeforeOlderDispose = js.Calls.Count(call => call == "disconnect");
        await typed.DisposeAsync();
        Assert.Equal(disconnectsBeforeOlderDispose, js.Calls.Count(call => call == "disconnect"));
        var replacement = js.StartedSessions[^1];
        Assert.Equal(MicrophoneSessionState.Running, replacement.State);
        var payload = LoudChunk();
        replacement.OnPcmChunk(payload);
        await using var reader = replacement.ReadChunksAsync().GetAsyncEnumerator();
        Assert.True(await reader.MoveNextAsync());
        Assert.Equal(payload, reader.Current.Payload);

        await recorder.ReleaseAsync(CancellationToken.None);
        Assert.Contains("release", js.Calls);
        Assert.False(await js.IsLiveAsync());
    }

    [Fact]
    public async Task CancellingThePumpBeforeDequeueLeavesThePackageSessionRunning()
    {
        var js = new PackageMicrophoneJsRuntime();
        var recorder = MicrophoneTestRecorder.Create(js);
        await using var recording = await recorder.StartAsync(CancellationToken.None);
        var session = js.StartedSessions.Single();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        var pump = new SpeechCaptureSessionPump(new InMemorySpeechSampleRing(5_000), NullLogger.Instance);
        Exception? sessionFailure = null;
        await pump.RunAsync(
            recording,
            (_, _) => Task.CompletedTask,
            failure => sessionFailure = failure,
            cancellation.Token);

        Assert.Null(sessionFailure);
        Assert.Equal(MicrophoneSessionState.Running, session.State);
        Assert.DoesNotContain("disconnect", js.Calls);
        Assert.DoesNotContain("release", js.Calls);
    }

    [Fact]
    public async Task WrongLengthChunkFaultsThePackageSession()
    {
        var js = new PackageMicrophoneJsRuntime();
        var recorder = MicrophoneTestRecorder.Create(js);
        await using var recording = await recorder.StartAsync(CancellationToken.None);
        js.StartedSessions.Single().OnPcmChunk(new byte[4]);

        var failure = await Assert.ThrowsAsync<MicrophoneException>(async () =>
        {
            await foreach (var _ in recording.Chunks)
            {
            }
        });

        Assert.Equal(MicrophoneErrorCode.InvalidChunk, failure.Code);
        Assert.Contains("Expected 640 bytes", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task NotAllowedErrorMapsToPermissionDenied()
    {
        var js = new PackageMicrophoneJsRuntime { AcquireErrorName = "NotAllowedError" };
        var recorder = MicrophoneTestRecorder.Create(js);
        var failure = await Assert.ThrowsAsync<MicrophoneAcquisitionException>(
            () => recorder.RequestAccessAsync(CancellationToken.None));

        Assert.Equal(MicrophoneAcquisitionFailureCode.PermissionDenied, failure.Code);
        Assert.DoesNotContain(js.Calls, call => call.StartsWith("micRecorder", StringComparison.Ordinal));
        Assert.DoesNotContain("start", js.Calls);
    }

    [Fact]
    public async Task ReportedRateMismatchIsRejected()
    {
        var js = new PackageMicrophoneJsRuntime { ReportedSampleRateHz = 48_000 };
        var recorder = MicrophoneTestRecorder.Create(js);
        var failure = await Assert.ThrowsAsync<MicrophoneAcquisitionException>(
            () => recorder.StartAsync(CancellationToken.None));
        var cause = Assert.IsType<InvalidOperationException>(failure.InnerException);
        Assert.Contains("rate=48000", cause.Message, StringComparison.Ordinal);
        Assert.Contains("rate=16000", cause.Message, StringComparison.Ordinal);
    }
}

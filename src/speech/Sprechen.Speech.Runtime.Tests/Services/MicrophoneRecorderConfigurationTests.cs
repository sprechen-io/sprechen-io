using Bunit;
using Microsoft.JSInterop;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(nameof(MicrophoneRecorderTestCollection))]
public sealed class MicrophoneRecorderConfigurationTests : TestContext
{
    [Fact]
    public async Task StartAsync_UsesDefaultTimesliceMilliseconds()
    {
        JSInterop.Setup<MicrophoneAcquisitionDto>("micRecorder.acquire", invocation =>
            invocation.Arguments.Count == 1
            && invocation.Arguments[0] is true).SetResult(new MicrophoneAcquisitionDto { SessionId = "1" });
        JSInterop.Setup<string>("micRecorder.connect", invocation =>
            invocation.Arguments.Count == 3 &&
            invocation.Arguments[2] is int timeslice &&
            timeslice == 20).SetResult("audio/pcm;rate=16000");

        JSInterop.SetupVoid("micRecorder.disconnect", _ => true).SetVoidResult();

        var recorder = MicrophoneTestRecorder.Create(JSInterop.JSRuntime);

        await using var recording = await recorder.StartAsync(CancellationToken.None);

        Assert.Equal("audio/pcm;rate=16000", recording.MimeType);
    }

    [Fact]
    public async Task ReadAsync_ReturnsTheAppliedTrackProcessing()
    {
        JSInterop.ArrangeAcquiredSession();
        JSInterop.Setup<MicrophoneTrackProcessingDto>("micRecorder.trackProcessing", _ => true)
            .SetResult(new MicrophoneTrackProcessingDto
            {
                EchoCancellation = true,
                NoiseSuppression = true,
                AutoGainControl = false
            });

        var recorder = MicrophoneTestRecorder.Create(JSInterop.JSRuntime);

        await recorder.RequestAccessAsync(CancellationToken.None);
        var processing = await recorder.ReadAsync(CancellationToken.None);

        Assert.True(processing.EchoCancellation);
        Assert.True(processing.NoiseSuppression);
        Assert.False(processing.AutoGainControl);
    }

    [Fact]
    public async Task ReadAsync_ReturnsUnknownWhenTheBridgeIsGone()
    {
        JSInterop.ArrangeAcquiredSession();
        JSInterop.Setup<MicrophoneTrackProcessingDto>("micRecorder.trackProcessing", _ => true)
            .SetException(new JSException("disconnected"));

        var recorder = MicrophoneTestRecorder.Create(JSInterop.JSRuntime);

        await recorder.RequestAccessAsync(CancellationToken.None);
        var processing = await recorder.ReadAsync(CancellationToken.None);

        Assert.Equal(CaptureTrackProcessing.Unknown, processing);
    }
}

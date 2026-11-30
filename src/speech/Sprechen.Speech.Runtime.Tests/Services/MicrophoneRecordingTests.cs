using System.Reflection;
using Bunit;
using Microsoft.JSInterop;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(nameof(MicrophoneRecordingTests))]
public sealed class MicrophoneRecordingTests : TestContext
{
    [Fact]
    public void PublicSurface_HasNoStaticStartFactoryOutsideTheLifecycleOwner()
    {
        var type = typeof(MicrophoneRecording);
        var factories = type
            .GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
            .Where(method => method.Name == "StartAsync")
            .ToArray();

        Assert.Empty(factories);
        foreach (var name in new[] { "OnChunk", "OnError", "OnStopped", "OnBrowserSessionEnded", "CreateLegacy" })
        {
            Assert.Null(type.GetMethod(
                name,
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static));
        }
    }

    [Fact]
    public async Task StartAsync_WhenTimesliceIsNonPositive_Throws()
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => MicrophoneRecordingTestFactory.StartAsync(
            JSInterop.JSRuntime,
            timesliceMilliseconds: 0,
            CancellationToken.None));
    }

    [Fact]
    public async Task StartAsync_WhenJsReturnsMimeType_TrimsMimeType()
    {
        JSInterop.ArrangeAcquiredSession();
        JSInterop.Setup<string>("micRecorder.connect", _ => true).SetResult(" audio/pcm;rate=16000 ");
        JSInterop.SetupVoid("micRecorder.disconnect", _ => true).SetVoidResult();

        await using var recording = await MicrophoneRecordingTestFactory.StartAsync(JSInterop.JSRuntime, timesliceMilliseconds: 20, CancellationToken.None);

        Assert.Equal("audio/pcm;rate=16000", recording.MimeType);
    }

    [Fact]
    public async Task StartAsync_WhenBrowserConnectFails_PublishesUnavailable()
    {
        JSInterop.ArrangeAcquiredSession();
        JSInterop.Setup<string>("micRecorder.connect", _ => true).SetException(new JSException("boom"));
        JSInterop.SetupVoid("micRecorder.release", _ => true).SetVoidResult();

        var failure = await Assert.ThrowsAsync<MicrophoneAcquisitionException>(
            () => MicrophoneRecordingTestFactory.StartAsync(
                JSInterop.JSRuntime,
                timesliceMilliseconds: 20,
                CancellationToken.None));

        Assert.Equal(MicrophoneAcquisitionFailureCode.Unavailable, failure.Code);
        Assert.IsType<JSException>(failure.InnerException);
    }
}

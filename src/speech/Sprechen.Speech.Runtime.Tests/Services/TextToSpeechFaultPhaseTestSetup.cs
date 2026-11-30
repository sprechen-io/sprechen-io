using Google.Protobuf;
using Grpc.Core;
using Moq;
using Sprechen.Proto;

namespace Sprechen.Speech.Runtime.Tests.Services;

internal static class TextToSpeechFaultPhaseTestSetup
{
    internal const string CollectionName = "Text-to-speech playback fault phases";
    internal const string ObservedTransportFaultDetail =
        "Error reading next message. HttpRequestException: TypeError: network error JSException: TypeError: network error";

    internal static TextToSpeechPlayerTestSetup CreateFaultPhaseSetup(
        Action? enqueueCalls = null,
        Action? resetCalls = null,
        Action? makeupCalls = null)
    {
        var setup = new TextToSpeechPlayerTestSetup();
        if (resetCalls is not null)
        {
            setup.PcmPlayer
                .Setup(player => player.ResetAsync(It.IsAny<CancellationToken>()))
                .Callback(() => resetCalls.Invoke())
                .Returns(ValueTask.CompletedTask);
        }

        if (makeupCalls is not null)
        {
            setup.PcmPlayer
                .Setup(player => player.SetMakeupAsync(It.IsAny<double>(), It.IsAny<CancellationToken>()))
                .Callback(() => makeupCalls.Invoke())
                .Returns(ValueTask.CompletedTask);
        }

        setup.PcmPlayer
            .Setup(player => player.EnqueuePcm16LeAsync(It.IsAny<byte[]>(), It.IsAny<CancellationToken>()))
            .Callback(() => enqueueCalls?.Invoke())
            .Returns(ValueTask.CompletedTask);
        setup.PcmPlayer
            .Setup(player => player.DrainAsync(It.IsAny<CancellationToken>()))
            .Returns(ValueTask.CompletedTask);
        return setup;
    }

    internal static AudioResponse CreateChunk()
    {
        return new AudioResponse
        {
            MimeType = AudioMimeType.AudioPcm,
            SampleRateHz = PcmAudioDefaults.DEFAULT_SAMPLE_RATE_HZ,
            Data = ByteString.CopyFrom(new byte[] { 1, 2, 3, 4 })
        };
    }

    internal static AsyncServerStreamingCall<AudioResponse> CreateCall(
        IAsyncStreamReader<AudioResponse> responseStream,
        Action? onDispose = null)
    {
        return new AsyncServerStreamingCall<AudioResponse>(
            responseStream,
            Task.FromResult(new Metadata()),
            () => Status.DefaultSuccess,
            () => new Metadata(),
            () => onDispose?.Invoke());
    }
}

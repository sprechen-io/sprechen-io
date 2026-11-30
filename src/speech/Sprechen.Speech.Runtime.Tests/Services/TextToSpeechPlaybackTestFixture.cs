using Google.Protobuf;
using Grpc.Core;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Sprechen.Proto;

namespace Sprechen.Speech.Runtime.Tests.Services;

internal static class TextToSpeechPlaybackTestFixture
{
    public static Mock<IPcmAudioPlayer> CreatePcmPlayer()
    {
        var pcmPlayer = new Mock<IPcmAudioPlayer>(MockBehavior.Strict);
        pcmPlayer
            .Setup(player => player.InitializeAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        pcmPlayer
            .Setup(player => player.ResetAsync(It.IsAny<CancellationToken>()))
            .Returns(ValueTask.CompletedTask);
        pcmPlayer
            .Setup(player => player.SetMakeupAsync(It.IsAny<double>(), It.IsAny<CancellationToken>()))
            .Returns(ValueTask.CompletedTask);
        return pcmPlayer;
    }

    public static AudioResponse CreatePcmResponse(byte[] bytes)
    {
        return new AudioResponse
        {
            MimeType = AudioMimeType.AudioPcm,
            SampleRateHz = PcmAudioDefaults.DEFAULT_SAMPLE_RATE_HZ,
            Data = ByteString.CopyFrom(bytes)
        };
    }

    public static AudioResponse CreateAlignedPcmChunk() => CreatePcmResponse([1, 2, 3, 4]);

    public static AsyncServerStreamingCall<AudioResponse> CreateStreamingCall(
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

    public static PcmAudioPlaybackLifecycle CreatePlaybackLifecycle(IPcmAudioPlayer pcmPlayer)
    {
        return new PcmAudioPlaybackLifecycle(
            pcmPlayer,
            NullLogger<PcmAudioPlaybackLifecycle>.Instance);
    }

    public static TextToSpeechPcmStreamPlayer CreatePcmStreamPlayer(IPcmAudioPlayer pcmPlayer)
    {
        return new TextToSpeechPcmStreamPlayer(CreatePlaybackLifecycle(pcmPlayer), new TtsOutputLoudnessMakeup());
    }
}

using Grpc.Core;
using Moq;
using Sprechen.Proto;
using Sprechen.Tests.TestDoubles;
using static Sprechen.Speech.Runtime.Tests.Services.TextToSpeechPlaybackTestFixture;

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

    internal static RpcException CreateObservedTransportFault()
        => new(new Status(StatusCode.Internal, ObservedTransportFaultDetail));

    internal static AsyncServerStreamingCall<AudioResponse> CreateReadCall(
        AudioResponse[] chunks,
        RpcException? terminalFault = null,
        Action? onDispose = null)
        => CreateStreamingCall(
            SequenceAsyncStreamReader<AudioResponse>.RespectingCancellation(chunks, terminalFault), onDispose);

    internal static Task SpeakAsync(TextToSpeechPlayer player, CancellationToken token = default)
        => player.SpeakAsync("Hallo", "de", token);
}

using Google.Protobuf;
using Grpc.Core;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Moq.Language.Flow;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Proto;
using SpeechGrpcClient = Sprechen.Proto.Speech.SpeechClient;

namespace Sprechen.Speech.Runtime.Tests.Services;

internal sealed class TextToSpeechPlayerTestSetup
{
    private readonly Mock<SpeechGrpcClient> _grpcClient = new(MockBehavior.Strict, new NoOpCallInvoker());

    public Mock<IPcmAudioPlayer> PcmPlayer { get; } = new(MockBehavior.Strict);
    public Mock<IEarconPlayer> EarconPlayer { get; } = new(MockBehavior.Strict);

    public TextToSpeechPlayerTestSetup()
    {
        PcmPlayer
            .Setup(player => player.InitializeAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        PcmPlayer
            .Setup(player => player.ResetAsync(It.IsAny<CancellationToken>()))
            .Returns(ValueTask.CompletedTask);
        PcmPlayer
            .Setup(player => player.SetMakeupAsync(It.IsAny<double>(), It.IsAny<CancellationToken>()))
            .Returns(ValueTask.CompletedTask);

        // Vor TTS soll nur der laufende Verarbeitungston enden; deshalb ist ausschließlich StopLoopingAsync eingerichtet.
        EarconPlayer
            .Setup(player => player.StopLoopingAsync(It.IsAny<CancellationToken>()))
            .Returns(ValueTask.CompletedTask);
    }

    public ISetup<SpeechGrpcClient, AsyncServerStreamingCall<AudioResponse>> SetUpStreamCall()
    {
        return _grpcClient.Setup(client => client.TextToSpeechToStream(
            It.IsAny<TextRequest>(),
            It.IsAny<Metadata>(),
            It.IsAny<DateTime?>(),
            It.IsAny<CancellationToken>()));
    }

    public TextToSpeechPlayer CreatePlayer(
        IBargeInCoordinator bargeIn,
        PolitenessLevel? politeness = null,
        TimeSpan? drainTimeout = null,
        TextToSpeechPlaybackCancellationState? playbackCancellation = null,
        ILogger<TextToSpeechPlaybackRunner>? logger = null)
    {
        var languagePreferences = new Mock<IUserLanguagePreferences>(MockBehavior.Strict);
        languagePreferences.SetupGet(p => p.SelectedPolitenessLevel).Returns(politeness);

        var pcmStreamPlayer = TextToSpeechPlaybackTestFixture.CreatePcmStreamPlayer(PcmPlayer.Object);
        var streamClient = new TextToSpeechStreamClient(_grpcClient.Object, languagePreferences.Object);
        var earconFeedback = new TextToSpeechEarconFeedback(
            EarconPlayer.Object, NullLogger<TextToSpeechEarconFeedback>.Instance, EarconId.ValidationAsrFail);
        var lifetime = new TextToSpeechPlaybackLifetime(
            bargeIn, new TextToSpeechPlaybackState(), playbackCancellation ?? new TextToSpeechPlaybackCancellationState());
        var firstAudioTimeout = TimeSpan.FromSeconds(15);
        var runner = drainTimeout is { } timeout
            ? new TextToSpeechPlaybackRunner(streamClient, pcmStreamPlayer, earconFeedback, lifetime, firstAudioTimeout, logger: logger)
            {
                DrainTimeout = timeout
            }
            : new TextToSpeechPlaybackRunner(streamClient, pcmStreamPlayer, earconFeedback, lifetime, firstAudioTimeout, logger: logger);

        return new TextToSpeechPlayer(runner, TestMicGateInfrastructure.NoOpObserver());
    }

    public static AsyncServerStreamingCall<AudioResponse> CreateStreamCall(params byte[][] pcmChunks)
    {
        var responses = pcmChunks.Select(bytes => new AudioResponse
        {
            MimeType = AudioMimeType.AudioPcm,
            SampleRateHz = PcmAudioDefaults.DEFAULT_SAMPLE_RATE_HZ,
            Data = ByteString.CopyFrom(bytes)
        }).ToArray();

        return new AsyncServerStreamingCall<AudioResponse>(
            new SequenceAsyncStreamReader<AudioResponse>(responses),
            Task.FromResult(new Metadata()),
            () => Status.DefaultSuccess,
            () => new Metadata(),
            () => { });
    }
}

using Grpc.Core;
using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Proto;
using Sprechen.Proto.Transport;

namespace Sprechen.Speech.Runtime.Tests.Services;

public sealed class TextToSpeechPlayerTests
{
    [Fact]
    public async Task SpeakAsync_WhenGrpcStreamsPcm_StopsEarconsAndInitializesResetsEnqueuesAndDrains()
    {
        var requestCapture = new Sprechen.Proto.TextRequest();
        var call = TextToSpeechPlayerTestSetup.CreateStreamCall([1, 2, 3, 4], [5, 6, 7, 8]);
        var setup = new TextToSpeechPlayerTestSetup();
        setup.SetUpStreamCall()
            .Callback<Sprechen.Proto.TextRequest, Metadata, DateTime?, CancellationToken>((request, _, _, _) => requestCapture = request)
            .Returns(call);

        var pcmPlayer = setup.PcmPlayer;
        pcmPlayer
            .Setup(player => player.EnqueuePcm16LeAsync(It.IsAny<byte[]>(), It.IsAny<CancellationToken>()))
            .Returns(ValueTask.CompletedTask);
        pcmPlayer
            .Setup(player => player.DrainAsync(It.IsAny<CancellationToken>()))
            .Returns(ValueTask.CompletedTask);

        var earconPlayer = setup.EarconPlayer;
        using var bargeIn = new BargeInCoordinator();
        var sut = setup.CreatePlayer(bargeIn, PolitenessLevel.Formal);

        await sut.SpeakAsync(" Hallo ", " de ", 1.3d, SpokenAnnouncementKind.Prompt, CancellationToken.None);

        Assert.Equal("Hallo", requestCapture.Text);
        Assert.Equal("de", requestCapture.LanguageCode);
        Assert.Equal(AudioMimeType.AudioPcm, requestCapture.DesiredMimeType);
        Assert.Equal(Sprechen.Proto.TextToSpeechPolitenessLevel.TtsPolitenessFormal, requestCapture.PolitenessLevel);
        Assert.True(requestCapture.HasSpeechRate);
        Assert.Equal(1.3f, requestCapture.SpeechRate);

        pcmPlayer.Verify(player => player.InitializeAsync(PcmAudioDefaults.DEFAULT_SAMPLE_RATE_HZ, It.IsAny<CancellationToken>()), Times.AtLeastOnce);
        pcmPlayer.Verify(player => player.ResetAsync(It.IsAny<CancellationToken>()), Times.Once);
        pcmPlayer.Verify(player => player.EnqueuePcm16LeAsync(It.IsAny<byte[]>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
        pcmPlayer.Verify(player => player.DrainAsync(It.IsAny<CancellationToken>()), Times.Once);
        earconPlayer.Verify(player => player.StopLoopingAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SpeakAsync_WhenPcmEnqueueFailsAfterScheduledAudio_ResetsPlayerAndRethrows()
    {
        var call = TextToSpeechPlayerTestSetup.CreateStreamCall([1, 2, 3, 4], [5, 6, 7, 8]);
        var setup = new TextToSpeechPlayerTestSetup();
        setup.SetUpStreamCall().Returns(call);

        var pcmPlayer = setup.PcmPlayer;
        pcmPlayer
            .SetupSequence(player => player.EnqueuePcm16LeAsync(It.IsAny<byte[]>(), It.IsAny<CancellationToken>()))
            .Returns(ValueTask.CompletedTask)
            .Throws(new InvalidOperationException("scheduled enqueue failed"));

        var earconPlayer = setup.EarconPlayer;
        using var bargeIn = new BargeInCoordinator();
        var sut = setup.CreatePlayer(bargeIn);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => sut.SpeakAsync("Hallo", "de", CancellationToken.None));

        Assert.Equal("scheduled enqueue failed", exception.Message);
        pcmPlayer.Verify(
            player => player.EnqueuePcm16LeAsync(It.IsAny<byte[]>(), It.IsAny<CancellationToken>()),
            Times.Exactly(2));
        // Nach dem vorbereitenden Reset muss der Fehler auch den bereits eingereihten ersten Block stoppen.
        pcmPlayer.Verify(player => player.ResetAsync(It.IsAny<CancellationToken>()), Times.Exactly(2));
        pcmPlayer.Verify(player => player.DrainAsync(It.IsAny<CancellationToken>()), Times.Never);
        earconPlayer.Verify(player => player.StopLoopingAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SpeakAsync_WhenDrainExceedsTimeout_ResetsPlayerAndThrowsSpeechErrorException()
    {
        var call = TextToSpeechPlayerTestSetup.CreateStreamCall([1, 2, 3, 4]);
        var setup = new TextToSpeechPlayerTestSetup();
        setup.SetUpStreamCall().Returns(call);

        var pcmPlayer = setup.PcmPlayer;
        pcmPlayer
            .Setup(player => player.EnqueuePcm16LeAsync(It.IsAny<byte[]>(), It.IsAny<CancellationToken>()))
            .Returns(ValueTask.CompletedTask);
        // Drain bleibt bis zum Tokenabbruch offen, damit der Timeout die Fehlerbereinigung auslösen muss.
        pcmPlayer
            .Setup(player => player.DrainAsync(It.IsAny<CancellationToken>()))
            .Returns((CancellationToken ct) => new ValueTask(Task.Delay(Timeout.Infinite, ct)));

        var earconPlayer = setup.EarconPlayer;
        using var bargeIn = new BargeInCoordinator();
        var sut = setup.CreatePlayer(bargeIn, drainTimeout: TimeSpan.FromMilliseconds(50));

        var exception = await Assert.ThrowsAsync<SpeechErrorException>(() => sut.SpeakAsync("Hallo", "de", CancellationToken.None));

        Assert.Equal(SpeechErrorCode.ProviderFailure, exception.ErrorCode);
        pcmPlayer.Verify(player => player.DrainAsync(It.IsAny<CancellationToken>()), Times.Once);
        // Neben der Vorbereitung wird beim Timeout erneut zurückgesetzt.
        pcmPlayer.Verify(player => player.ResetAsync(It.IsAny<CancellationToken>()), Times.Exactly(2));
        earconPlayer.Verify(player => player.StopLoopingAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    // gRPC transport outcomes
    [Fact]
    public async Task SpeakAsync_WhenGrpcCallIsCancelled_ResetsPlayerAndThrowsOperationCanceledException()
    {
        var setup = new TextToSpeechPlayerTestSetup();
        setup.SetUpStreamCall().Throws(new RpcException(new Status(StatusCode.Cancelled, "cancelled")));

        var pcmPlayer = setup.PcmPlayer;
        var earconPlayer = setup.EarconPlayer;
        using var bargeIn = new BargeInCoordinator();
        var sut = setup.CreatePlayer(bargeIn);

        await Assert.ThrowsAsync<OperationCanceledException>(() => sut.SpeakAsync("Hallo", "de", CancellationToken.None));

        pcmPlayer.Verify(player => player.ResetAsync(It.IsAny<CancellationToken>()), Times.AtLeastOnce);
        earconPlayer.Verify(player => player.StopLoopingAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SpeakAsync_WhenGrpcCallFails_ResetsPlayerAndThrowsSpeechErrorException()
    {
        var trailers = SprechenGrpcErrorMetadata.CreateTrailers(SprechenErrorCode.ProviderFailure);
        var setup = new TextToSpeechPlayerTestSetup();
        setup.SetUpStreamCall().Throws(new RpcException(new Status(StatusCode.Internal, "down"), trailers));

        var pcmPlayer = setup.PcmPlayer;
        var earconPlayer = setup.EarconPlayer;
        using var bargeIn = new BargeInCoordinator();
        var sut = setup.CreatePlayer(bargeIn);

        var exception = await Assert.ThrowsAsync<SpeechErrorException>(() => sut.SpeakAsync("Hallo", "de", CancellationToken.None));

        Assert.Equal(SpeechErrorCode.ProviderFailure, exception.ErrorCode);
        Assert.Equal("down", exception.Message);

        pcmPlayer.Verify(player => player.ResetAsync(It.IsAny<CancellationToken>()), Times.AtLeastOnce);
        earconPlayer.Verify(player => player.StopLoopingAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SpeakAsync_WhenGrpcReturnsNoAudio_ResetsPlayerAndThrowsInvalidOperationException()
    {
        var call = TextToSpeechPlayerTestSetup.CreateStreamCall();
        var setup = new TextToSpeechPlayerTestSetup();
        setup.SetUpStreamCall().Returns(call);

        var pcmPlayer = setup.PcmPlayer;
        var earconPlayer = setup.EarconPlayer;
        using var bargeIn = new BargeInCoordinator();
        var sut = setup.CreatePlayer(bargeIn);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => sut.SpeakAsync("Hallo", "de", CancellationToken.None));

        Assert.Contains("no audio", exception.Message, StringComparison.OrdinalIgnoreCase);
        // Ein Reset bereitet die Wiedergabe vor, der zweite räumt nach dem Fehler auf.
        pcmPlayer.Verify(player => player.ResetAsync(It.IsAny<CancellationToken>()), Times.Exactly(2));
        earconPlayer.Verify(player => player.StopLoopingAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}

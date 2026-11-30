using Google.Protobuf;
using Grpc.Core;
using Sprechen.Proto;
using Moq;
using AppKeytermComposition = Sprechen.Speech.App.Contracts.Services.KeytermComposition;
using AppRecognitionProfile = Sprechen.Speech.App.Contracts.Services.RecognitionProfile;

namespace Sprechen.Speech.Runtime.Tests.Services;

public sealed class GrpcAudioChunkSendLoopTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task WriteAsync_SendsFirstChunkOptionsOnFirstNonEmptyChunk(bool streamChunks)
    {
        List<AudioChunk> messages = [];
        using var cancellation = new CancellationTokenSource();
        var stream = new Mock<IClientStreamWriter<AudioChunk>>(MockBehavior.Strict);
        stream.SetupProperty(item => item.WriteOptions);
        stream.Setup(item => item.WriteAsync(It.IsAny<AudioChunk>(), cancellation.Token))
            .Callback<AudioChunk, CancellationToken>((chunk, _) => messages.Add(chunk))
            .Returns(Task.CompletedTask);
        stream.Setup(item => item.CompleteAsync()).Returns(Task.CompletedTask);

        IReadOnlyList<byte[]> chunks = [[], [1, 2], [], [3]];
        var options = new GrpcAudioChunkSendLoop.RequestOptions(
            SpeechAudioMimeType.Pcm,
            " de ",
            AppRecognitionProfile.Spelling,
            new SpeechKeyterms(["Berlin"], AppKeytermComposition.WithoutServerBase),
            IsDiagnostic: true);
        var sendLoop = new GrpcAudioChunkSendLoop();
        await (streamChunks
            ? sendLoop.WriteAsync(chunks.ToAsyncEnumerable(), stream.Object, options, cancellation.Token)
            : sendLoop.WriteAsync(chunks, stream.Object, options, cancellation.Token));

        Assert.Collection(
            messages,
            first =>
            {
                var expected = new AudioChunk
                {
                    Data = ByteString.CopyFrom([1, 2]),
                    MimeType = AudioMimeType.AudioPcm,
                    LanguageCode = "de",
                    RecognitionProfile = Sprechen.Proto.RecognitionProfile.Spelling,
                    Keyterms = { "Berlin" },
                    KeytermComposition = Sprechen.Proto.KeytermComposition.WithoutServerBase,
                    DiagnosticSession = true
                };
                Assert.Equal(expected.ToByteArray(), first.ToByteArray());
            },
            second =>
            {
                var expected = new AudioChunk
                {
                    Data = ByteString.CopyFrom([3]),
                    MimeType = AudioMimeType.AudioPcm
                };
                Assert.Equal(expected.ToByteArray(), second.ToByteArray());
            });
        stream.Verify(item => item.CompleteAsync(), Times.Once);
    }

    [Fact]
    public async Task WriteAsync_WhenWriteFails_CompletesRequestStreamBestEffort()
    {
        var stream = new Mock<IClientStreamWriter<AudioChunk>>(MockBehavior.Strict);
        stream.SetupProperty(item => item.WriteOptions);
        stream.Setup(item => item.WriteAsync(It.IsAny<AudioChunk>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("write failed"));
        stream.Setup(item => item.CompleteAsync()).Returns(Task.CompletedTask);

        await Assert.ThrowsAsync<InvalidOperationException>(() => new GrpcAudioChunkSendLoop().WriteAsync(
            [[1]],
            stream.Object,
            new GrpcAudioChunkSendLoop.RequestOptions(SpeechAudioMimeType.Pcm),
            CancellationToken.None));

        stream.Verify(item => item.CompleteAsync(), Times.Once);
    }
}

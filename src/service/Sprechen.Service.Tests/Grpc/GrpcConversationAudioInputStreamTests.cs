using Google.Protobuf;
using Grpc.Core;
using Moq;
using Sprechen.Service.Grpc;
using Xunit;
using SprechenProto = Sprechen.Proto;

namespace Sprechen.Service.Tests.Grpc;

public sealed class GrpcConversationAudioInputStreamTests
{
    [Fact]
    public void Constructor_WhenClockIsMissing_RejectsTheTimeProviderArgument()
    {
        var error = Assert.Throws<ArgumentNullException>(() =>
            new GrpcConversationAudioInputStream(TimeSpan.FromSeconds(30), timeProvider: null!));

        Assert.Equal("timeProvider", error.ParamName);
    }

    [Fact]
    public async Task ReadAllChunksAsync_WhenDeadlineHasExpired_CompletesWithoutStartingAnotherRead()
    {
        var timeout = TimeSpan.FromSeconds(30);
        var now = DateTimeOffset.UnixEpoch;
        var clock = new Mock<TimeProvider>(MockBehavior.Strict);
        clock.Setup(provider => provider.GetUtcNow()).Returns(() => now);
        var inputStream = new GrpcConversationAudioInputStream(timeout, clock.Object);

        byte[] audio = [0x1, 0x2];
        var requestStream = new Mock<IAsyncStreamReader<SprechenProto.AudioChunk>>(MockBehavior.Strict);
        requestStream.Setup(reader => reader.MoveNext(It.IsAny<CancellationToken>())).ReturnsAsync(true);
        requestStream.SetupGet(reader => reader.Current).Returns(new SprechenProto.AudioChunk
        {
            Data = ByteString.CopyFrom(audio)
        });

        await using var chunks = inputStream.ReadAllChunksAsync([], requestStream.Object, CancellationToken.None)
            .GetAsyncEnumerator();
        Assert.True(await chunks.MoveNextAsync());
        Assert.Equal(audio, chunks.Current);
        Assert.Equal(GrpcConversationAudioInputCompletionReason.None, inputStream.CompletionReason);

        now += timeout;

        Assert.False(await chunks.MoveNextAsync());
        Assert.Equal(GrpcConversationAudioInputCompletionReason.InactivityTimeout, inputStream.CompletionReason);
        requestStream.Verify(reader => reader.MoveNext(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ReadAllChunksAsync_WhenClientStopsSendingChunks_CompletesByInactivityTimeout()
    {
        var requestStream = new ChannelAsyncStreamReader<SprechenProto.AudioChunk>();
        var inputStream = new GrpcConversationAudioInputStream(TimeSpan.FromMilliseconds(30));
        var chunks = new List<byte[]>();

        await foreach (var chunk in inputStream.ReadAllChunksAsync(
                           new[] { new byte[] { 0x1, 0x2 } },
                           requestStream,
                           CancellationToken.None))
        {
            chunks.Add(chunk);
        }

        var bufferedChunk = Assert.Single(chunks);
        Assert.Equal(new byte[] { 0x1, 0x2 }, bufferedChunk);
        Assert.True(inputStream.CompletedByInactivityTimeout);
        Assert.Equal(GrpcConversationAudioInputCompletionReason.InactivityTimeout, inputStream.CompletionReason);
    }

    [Fact]
    public async Task ReadAllChunksAsync_WhenOnlyEmptyChunksArrive_DoesNotRefreshInactivityTimeout()
    {
        var requestStream = new ChannelAsyncStreamReader<SprechenProto.AudioChunk>();
        requestStream.Write(new SprechenProto.AudioChunk
        {
            Data = ByteString.Empty
        });

        var inputStream = new GrpcConversationAudioInputStream(TimeSpan.FromMilliseconds(30));
        var chunks = new List<byte[]>();

        await foreach (var chunk in inputStream.ReadAllChunksAsync(
                           Array.Empty<byte[]>(),
                           requestStream,
                           CancellationToken.None))
        {
            chunks.Add(chunk);
        }

        Assert.Empty(chunks);
        Assert.True(inputStream.CompletedByInactivityTimeout);
        Assert.Equal(GrpcConversationAudioInputCompletionReason.InactivityTimeout, inputStream.CompletionReason);
    }

    [Fact]
    public async Task ReadAllChunksAsync_WhenCancellationIsRequested_PropagatesCancellation()
    {
        using var cts = new CancellationTokenSource();
        var requestStream = new ChannelAsyncStreamReader<SprechenProto.AudioChunk>();
        var inputStream = new GrpcConversationAudioInputStream(TimeSpan.FromSeconds(1));

        cts.CancelAfter(TimeSpan.FromMilliseconds(30));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
        {
            await foreach (var _ in inputStream.ReadAllChunksAsync(
                               Array.Empty<byte[]>(),
                               requestStream,
                               cts.Token))
            {
            }
        });

        Assert.False(inputStream.CompletedByInactivityTimeout);
        Assert.Equal(GrpcConversationAudioInputCompletionReason.None, inputStream.CompletionReason);
    }

    [Fact]
    public async Task ReadAllChunksAsync_WhenRequestCompletes_NaturalCompletionIsRecorded()
    {
        var requestStream = new ChannelAsyncStreamReader<SprechenProto.AudioChunk>();
        requestStream.Complete();
        var inputStream = new GrpcConversationAudioInputStream(TimeSpan.FromSeconds(1));
        var chunks = new List<byte[]>();

        await foreach (var chunk in inputStream.ReadAllChunksAsync(
                           new[] { new byte[] { 0x1 } },
                           requestStream,
                           CancellationToken.None))
        {
            chunks.Add(chunk);
        }

        Assert.Single(chunks);
        Assert.False(inputStream.CompletedByInactivityTimeout);
        Assert.Equal(GrpcConversationAudioInputCompletionReason.Natural, inputStream.CompletionReason);
    }
}

using Grpc.Core;
using Sprechen.Proto;
using static Sprechen.Speech.Runtime.Tests.Services.TextToSpeechFaultPhaseTestSetup;
using Sprechen.Tests.TestDoubles;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(CollectionName)]
public sealed class TextToSpeechFirstReadRetryTests
{
    [Fact]
    public async Task SpeakAsync_WhenFirstStreamReadFailsWithMeasuredInternalNetworkError_RetriesOnceThenRethrows()
    {
        var enqueueCalls = 0;
        var streamCalls = 0;
        var setup = CreateFaultPhaseSetup(enqueueCalls: () => enqueueCalls++);
        setup.SetUpStreamCall()
            .Returns(() =>
            {
                streamCalls++;
                return CreateCall(
                    SequenceAsyncStreamReader<AudioResponse>.RespectingCancellation(
                        Array.Empty<AudioResponse>(),
                        new RpcException(new Status(StatusCode.Internal, ObservedTransportFaultDetail))));
            });
        var sut = setup.CreatePlayer(new BargeInCoordinator());

        var exception = await Assert.ThrowsAsync<SpeechErrorException>(
            () => sut.SpeakAsync("Hallo", "de", CancellationToken.None));

        Assert.Equal(SpeechErrorCode.Unspecified, exception.ErrorCode);
        Assert.Equal(ObservedTransportFaultDetail, exception.Message);
        Assert.Equal(2, streamCalls);
        Assert.Equal(0, enqueueCalls);
    }

    [Fact]
    public async Task SpeakAsync_WhenFirstReadFailsMeasuredNetworkError_RetriesOnceAndCompletesSecondAttempt()
    {
        var enqueueCalls = 0;
        var streamCalls = 0;
        var resetCalls = 0;
        var makeupCalls = 0;
        var disposedCalls = 0;
        var setup = CreateFaultPhaseSetup(
            enqueueCalls: () => enqueueCalls++,
            resetCalls: () =>
            {
                if (streamCalls >= 1)
                {
                    Assert.True(disposedCalls >= 1);
                }

                resetCalls++;
            },
            makeupCalls: () => makeupCalls++);
        setup.SetUpStreamCall()
            .Returns(() =>
            {
                streamCalls++;
                if (streamCalls == 2)
                {
                    Assert.Equal(1, disposedCalls);
                }

                if (streamCalls == 1)
                {
                    return CreateCall(
                        SequenceAsyncStreamReader<AudioResponse>.RespectingCancellation(
                            Array.Empty<AudioResponse>(),
                            new RpcException(new Status(StatusCode.Internal, ObservedTransportFaultDetail))),
                        onDispose: () => disposedCalls++);
                }

                return CreateCall(
                    SequenceAsyncStreamReader<AudioResponse>.RespectingCancellation([CreateChunk()]),
                    onDispose: () => disposedCalls++);
            });
        var sut = setup.CreatePlayer(new BargeInCoordinator());

        await sut.SpeakAsync("Hallo", "de", CancellationToken.None);

        Assert.Equal(2, streamCalls);
        Assert.Equal(1, enqueueCalls);
        Assert.True(resetCalls >= 2);
        Assert.True(makeupCalls >= 2);
        Assert.Equal(2, disposedCalls);
    }

    [Fact]
    public async Task SpeakAsync_RetryKeepsOneLogicalPlaybackIdAcrossPhysicalAttempts()
    {
        var logger = new RecordingLogger<TextToSpeechPlaybackRunner>();
        var streamCalls = 0;
        var setup = CreateFaultPhaseSetup();
        setup.SetUpStreamCall()
            .Returns(() =>
            {
                streamCalls++;
                if (streamCalls == 1)
                {
                    return CreateCall(
                        SequenceAsyncStreamReader<AudioResponse>.RespectingCancellation(
                            Array.Empty<AudioResponse>(),
                            new RpcException(new Status(StatusCode.Internal, ObservedTransportFaultDetail))));
                }

                return CreateCall(SequenceAsyncStreamReader<AudioResponse>.RespectingCancellation([CreateChunk()]));
            });
        var sut = setup.CreatePlayer(new BargeInCoordinator(), logger: logger);

        await sut.SpeakAsync("Hallo", "de", CancellationToken.None);

        var started = logger.Entries.Where(entry => entry.EventId.Id == 4001).ToArray();
        var attempts = logger.Entries.Where(entry => entry.EventId.Id == 4002).ToArray();
        var completed = logger.Entries.Where(entry => entry.EventId.Id == 4004).ToArray();
        Assert.Single(started);
        Assert.Equal(2, attempts.Length);
        Assert.Single(completed);
        var logicalId = ExtractGuid(started[0].Message).ToString();
        Assert.Contains(logicalId, attempts[0].Message, StringComparison.Ordinal);
        Assert.Contains(logicalId, attempts[1].Message, StringComparison.Ordinal);
        Assert.Contains(logicalId, completed[0].Message, StringComparison.Ordinal);
        Assert.DoesNotContain("Recovered", string.Join('\n', logger.Entries.Select(entry => entry.Message)), StringComparison.Ordinal);
        Assert.DoesNotContain("Hallo", string.Join('\n', logger.Entries.Select(entry => entry.Message)), StringComparison.Ordinal);
    }

    private static Guid ExtractGuid(string message)
    {
        foreach (var token in message.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (Guid.TryParse(token, out var id))
            {
                return id;
            }
        }

        throw new InvalidOperationException($"No GUID in '{message}'.");
    }
}

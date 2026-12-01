using static Sprechen.Speech.Runtime.Tests.Services.TextToSpeechFaultPhaseTestSetup;
using static Sprechen.Speech.Runtime.Tests.Services.TextToSpeechPlaybackTestFixture;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(CollectionName)]
public sealed class TextToSpeechFirstReadRetryTests
{
    [Fact]
    public async Task SpeakAsync_WhenFirstStreamReadFailsWithMeasuredInternalNetworkError_RetriesOnceThenRethrows()
    {
        var enqueueCalls = 0;
        var setup = CreateFaultPhaseSetup(enqueueCalls: () => enqueueCalls++);
        setup.SetUpCountedStreamCall(_ => CreateReadCall([], CreateObservedTransportFault()));
        var sut = setup.CreatePlayer();

        var exception = await Assert.ThrowsAsync<SpeechErrorException>(
            () => SpeakAsync(sut));

        Assert.Equal(SpeechErrorCode.Unspecified, exception.ErrorCode);
        Assert.Equal(ObservedTransportFaultDetail, exception.Message);
        Assert.Equal(2, setup.StreamCalls);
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
                    return CreateReadCall([], CreateObservedTransportFault(),
                        onDispose: () => disposedCalls++);
                }

                return CreateReadCall([CreateAlignedPcmChunk()], onDispose: () => disposedCalls++);
            });
        var sut = setup.CreatePlayer();

        await SpeakAsync(sut);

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
        var setup = CreateFaultPhaseSetup();
        setup.SetUpCountedStreamCall(call => call == 1
            ? CreateReadCall([], CreateObservedTransportFault())
            : CreateReadCall([CreateAlignedPcmChunk()]));
        var sut = setup.CreatePlayer(new BargeInCoordinator(), logger: logger);

        await SpeakAsync(sut);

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

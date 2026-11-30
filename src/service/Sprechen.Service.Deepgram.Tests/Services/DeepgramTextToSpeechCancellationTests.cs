using global::Deepgram.Models.Speak.v2.WebSocket;
using Moq;
using Xunit;
using static Sprechen.Service.Deepgram.Tests.Services.DeepgramTextToSpeechTestSetup;
using DeepgramSpeakWebSocketClient = global::Deepgram.Clients.Interfaces.v2.ISpeakWebSocketClient;

namespace Sprechen.Service.Deepgram.Tests.Services;

[Collection(nameof(DeepgramTextToSpeechAdapterTests))]
public sealed class DeepgramTextToSpeechCancellationTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SynthesizeAsync_CancelledConnect_ReleasesSlotForSuccessfulNextClient(bool throwCancellation)
    {
        var started = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        var pending = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var firstClient = new Mock<DeepgramSpeakWebSocketClient>();
        SetUpDisposal(firstClient);
        firstClient.Setup(ConnectRequest)
            .Callback<SpeakSchema, CancellationTokenSource, Dictionary<string, string>, Dictionary<string, string>>((_, source, _, _) =>
            {
                var token = source.Token;
                token.Register(() =>
                {
                    if (throwCancellation) pending.TrySetCanceled(token);
                    else pending.TrySetResult(false);
                });
                started.TrySetResult(token);
            }).Returns(pending.Task);

        var nextClient = CreateConnectedAudioClient([4, 2], MockBehavior.Loose);
        SetUpDisposal(nextClient);
        var factory = DelegatingDeepgramSpeakWebSocketClientFactory.FromQueue(firstClient.Object, nextClient.Object);
        var adapter = CreateAdapter(new DeepgramOptions { ApiKey = "synthetic", TtsMaxConcurrency = 1 }, factory);
        using var caller = new CancellationTokenSource();
        using var waitingCaller = new CancellationTokenSource();
        var first = ReadSynthesisAsync(adapter, caller.Token);
        var sdkToken = await started.Task.WaitAsync(TimeSpan.FromSeconds(2));
        try
        {
            var waiting = ReadSynthesisAsync(adapter, waitingCaller.Token);
            Assert.Equal(1, factory.CreateCalls);
            waitingCaller.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => waiting.WaitAsync(TimeSpan.FromSeconds(2)));
            Assert.Equal(1, factory.CreateCalls);
            caller.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => first.WaitAsync(TimeSpan.FromSeconds(2)));
            Assert.True(sdkToken.IsCancellationRequested);
            var received = await ReadSynthesisAsync(adapter, CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(2));
            Assert.Equal(new byte[] { 4, 2 }, Assert.Single(received).Data);
            Assert.Equal(2, factory.CreateCalls);
            VerifyDisposedOnce(firstClient);
            VerifyDisposedOnce(nextClient);
        }
        finally
        {
            pending.TrySetCanceled();
            try { await first.WaitAsync(TimeSpan.FromSeconds(2)); }
            catch (OperationCanceledException) { }
        }
    }

    [Fact]
    public async Task SynthesizeAsync_CancelledBeforeStart_DoesNotCreateClient()
    {
        var adapter = CreateAdapter(new DeepgramOptions { ApiKey = "synthetic" });
        using var caller = new CancellationTokenSource();
        caller.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => ReadSynthesisAsync(adapter, caller.Token));
    }

    [Fact]
    public async Task SynthesizeAsync_CancelledAtSuccessfulConnect_StopsBeforeReleasingClient()
    {
        using var caller = new CancellationTokenSource();
        bool? cleanupWasCancelled = null;
        var client = CreateSubscribedClient();
        client.Setup(ConnectRequest).Callback(caller.Cancel).ReturnsAsync(true);
        SetUpStopCancellationWitness(client, cancelled => cleanupWasCancelled = cancelled);
        var (adapter, _) = CreateAdapterWithDisposableClient(client, new DeepgramOptions { ApiKey = "synthetic" });
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => ReadSynthesisAsync(adapter, caller.Token));
        Assert.False(cleanupWasCancelled);
        client.VerifyAll();
    }
}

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
        firstClient.As<IDisposable>().Setup(x => x.Dispose());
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

        EventHandler<AudioResponse>? audio = null;
        EventHandler<FlushedResponse>? flushed = null;
        var nextClient = new Mock<DeepgramSpeakWebSocketClient>();
        nextClient.As<IDisposable>().Setup(x => x.Dispose());
        nextClient.Setup(x => x.Subscribe(It.IsAny<EventHandler<AudioResponse>>()))
            .Callback<EventHandler<AudioResponse>>(handler => audio = handler).ReturnsAsync(true);
        nextClient.Setup(x => x.Subscribe(It.IsAny<EventHandler<FlushedResponse>>()))
            .Callback<EventHandler<FlushedResponse>>(handler => flushed = handler).ReturnsAsync(true);
        nextClient.Setup(ConnectRequest).ReturnsAsync(true);
        nextClient.Setup(x => x.SpeakWithText(It.IsAny<string>()))
            .Callback(() => audio!(null, new AudioResponse { Stream = new MemoryStream(new byte[] { 4, 2 }) }));
        nextClient.Setup(x => x.Flush()).Callback(() => flushed!(null, new FlushedResponse()));
        var clients = new Queue<DeepgramSpeakWebSocketClient>(new[] { firstClient.Object, nextClient.Object });
        var factory = new DelegatingDeepgramSpeakWebSocketClientFactory(() => clients.Dequeue());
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
            firstClient.As<IDisposable>().Verify(x => x.Dispose(), Times.Once);
            nextClient.As<IDisposable>().Verify(x => x.Dispose(), Times.Once);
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
        client.Setup(x => x.Stop(It.IsAny<CancellationTokenSource>(), false))
            .Callback<CancellationTokenSource, bool>((source, _) => cleanupWasCancelled = source.IsCancellationRequested)
            .ReturnsAsync(true);
        client.As<IDisposable>().Setup(x => x.Dispose());
        var adapter = CreateAdapter(
            new DeepgramOptions { ApiKey = "synthetic" },
            new DelegatingDeepgramSpeakWebSocketClientFactory(() => client.Object));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => ReadSynthesisAsync(adapter, caller.Token));
        Assert.False(cleanupWasCancelled);
        client.VerifyAll();
    }
}

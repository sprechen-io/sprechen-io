using Moq;
using System.Net.WebSockets;
using Xunit;
using static Sprechen.Service.Deepgram.Tests.Services.DeepgramTextToSpeechTestSetup;
using DeepgramSpeakWebSocketClient = global::Deepgram.Clients.Interfaces.v2.ISpeakWebSocketClient;

namespace Sprechen.Service.Deepgram.Tests.Services;

[Collection(nameof(DeepgramTextToSpeechAdapterTests))]
public sealed class DeepgramTextToSpeechRateLimitTests
{
    [Fact]
    public async Task SynthesizeAsync_WhenConnectReturns429_ThrowsRateLimited()
    {
        var clients = Enumerable.Range(0, 3).Select(_ => CreateRateLimitedClient()).ToArray();
        var next = 0;
        var factory = new DelegatingDeepgramSpeakWebSocketClientFactory(() => clients[next++].Object);
        var adapter = CreateAdapter(new DeepgramOptions
        {
            ApiKey = "synthetic",
            TtsRateLimitMaxRetries = 2,
            TtsRateLimitInitialDelayMs = 0,
            TtsRateLimitMaxDelayMs = 0
        }, factory);
        using var caller = new CancellationTokenSource();
        var synthesis = ReadSynthesisAsync(adapter, caller.Token);
        try
        {
            var exception = await Assert.ThrowsAsync<SpeechProviderRateLimitedException>(() => synthesis.WaitAsync(TimeSpan.FromSeconds(2)));
            Assert.Equal("Deepgram", exception.Provider);
            Assert.Equal("TextToSpeech", exception.Operation);
            Assert.Equal(3, factory.CreateCalls);
            foreach (var client in clients)
            {
                client.Verify(ConnectRequest, Times.Once);
                VerifyDisposedOnce(client);
                client.Verify(x => x.SpeakWithText(It.IsAny<string>()), Times.Never);
            }
        }
        finally
        {
            caller.Cancel();
            try { await synthesis.WaitAsync(TimeSpan.FromSeconds(2)); }
            catch (OperationCanceledException) { }
            catch (SpeechProviderRateLimitedException) { }
        }
    }

    [Fact]
    public async Task SynthesizeAsync_RateLimitedThenConnected_ReceivesAudioFromFreshClient()
    {
        var failed = CreateRateLimitedClient();
        bool? cleanupWasCancelled = null;
        var fresh = CreateConnectedAudioClient([8, 4], MockBehavior.Strict);
        fresh.Setup(x => x.SendClose(false, It.IsAny<CancellationTokenSource>()))
            .Callback<bool, CancellationTokenSource>((_, source) => cleanupWasCancelled = source.IsCancellationRequested)
            .Returns(Task.CompletedTask);
        SetUpDisposal(fresh);
        var factory = DelegatingDeepgramSpeakWebSocketClientFactory.FromQueue(failed.Object, fresh.Object);
        var adapter = CreateAdapter(new DeepgramOptions
        {
            ApiKey = "synthetic",
            TtsRateLimitInitialDelayMs = 0,
            TtsRateLimitMaxDelayMs = 0
        }, factory);
        using var caller = new CancellationTokenSource();
        var synthesis = ReadSynthesisAsync(adapter, caller.Token);
        try
        {
            Assert.Equal(new byte[] { 8, 4 }, Assert.Single(await synthesis.WaitAsync(TimeSpan.FromSeconds(2))).Data);
            Assert.Equal(2, factory.CreateCalls);
            Assert.False(cleanupWasCancelled);
            VerifyDisposedOnce(failed);
            failed.Verify(ConnectRequest, Times.Once);
            fresh.VerifyAll();
        }
        finally
        {
            caller.Cancel();
            try { await synthesis.WaitAsync(TimeSpan.FromSeconds(2)); }
            catch (OperationCanceledException) { }
        }
    }

    [Fact]
    public async Task SynthesizeAsync_CancelledDuringBackoff_DisposesFailedClientWithoutAnotherAttempt()
    {
        var disposed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var failed = CreateRateLimitedClient();
        SetUpDisposal(failed).Callback(() => disposed.TrySetResult());
        var factory = new DelegatingDeepgramSpeakWebSocketClientFactory(() => failed.Object);
        var adapter = CreateAdapter(new DeepgramOptions
        {
            ApiKey = "synthetic",
            TtsRateLimitInitialDelayMs = 30000,
            TtsRateLimitMaxDelayMs = 30000
        }, factory);
        using var caller = new CancellationTokenSource();
        var synthesis = ReadSynthesisAsync(adapter, caller.Token);
        try
        {
            await disposed.Task.WaitAsync(TimeSpan.FromSeconds(2));
            Assert.False(synthesis.IsCompleted);
            caller.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => synthesis.WaitAsync(TimeSpan.FromSeconds(2)));
            Assert.Equal(1, factory.CreateCalls);
            failed.Verify(ConnectRequest, Times.Once);
            VerifyDisposedOnce(failed);
        }
        finally
        {
            caller.Cancel();
            try { await synthesis.WaitAsync(TimeSpan.FromSeconds(2)); }
            catch (OperationCanceledException) { }
        }
    }

    private static Mock<DeepgramSpeakWebSocketClient> CreateRateLimitedClient()
    {
        var client = CreateSubscribedClient();
        client.SetupSequence(ConnectRequest)
            .ThrowsAsync(new WebSocketException("The server returned status code '429' when status code '101' was expected."))
            .ReturnsAsync(true);
        client.Setup(x => x.SpeakWithText(It.IsAny<string>()));
        client.Setup(x => x.Flush());
        client.Setup(x => x.Stop(It.IsAny<CancellationTokenSource>(), false)).ReturnsAsync(true);
        client.Setup(x => x.SendClose(false, It.IsAny<CancellationTokenSource>())).Returns(Task.CompletedTask);
        SetUpDisposal(client);
        return client;
    }
}

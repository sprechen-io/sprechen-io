using Bunit;
using Grpc.Core;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using Moq;
using Sprechen.Proto;
using Sprechen.Speech.App.GrpcInfrastructure.Extensions;
using Sprechen.Web.SpeechComponents;
using static Sprechen.Voice.App.Tests.Components.SpeechCaptureTextToSpeechAnnouncerFixture;

namespace Sprechen.Voice.App.Tests.Components;

[Collection(nameof(SpeechCaptureTextToSpeechAnnouncerTests))]
public sealed class SpeechCaptureTextToSpeechAnnouncerPlaybackTimeoutTests : TestContext
{
    [Fact]
    public async Task OnStopped_WhenActualPlaybackTimesOut_FailureAnnouncementIsBoundedAndCuesRemainPerCall()
    {
        var messageBus = CreateGermanMessageBus(Services);
        var settled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var loggedErrors = new System.Collections.Concurrent.ConcurrentQueue<Exception>();
        var logger = new Mock<ILogger<SpeechCaptureTextToSpeechAnnouncer>>();
        logger.Setup(l => l.Log(It.IsAny<LogLevel>(), It.IsAny<EventId>(), It.IsAny<It.IsAnyType>(),
                It.IsAny<Exception?>(), It.IsAny<Func<It.IsAnyType, Exception?, string>>()))
            .Callback(new InvocationAction(invocation =>
            {
                if (invocation.Arguments[3] is Exception error)
                {
                    loggedErrors.Enqueue(error);
                    if (loggedErrors.Count == 2) settled.TrySetResult();
                }
            }));
        Services.AddSingleton(logger.Object);
        Services.AddLogging();
        Services.AddSingleton(Mock.Of<IUserLanguagePreferences>());
        Services.AddSingleton<IBargeInCoordinator>(new BargeInCoordinator());
        Services.AddSingleton(Mock.Of<ITextToSpeechPlaybackState>());
        Services.AddSingleton(Mock.Of<IMicGateState>());
        var pcm = new Mock<IPcmAudioPlayer>();
        pcm.Setup(p => p.InitializeAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        pcm.Setup(p => p.ResetAsync(It.IsAny<CancellationToken>())).Returns(ValueTask.CompletedTask);
        pcm.Setup(p => p.SetMakeupAsync(It.IsAny<double>(), It.IsAny<CancellationToken>())).Returns(ValueTask.CompletedTask);
        Services.AddSingleton(pcm.Object);
        var earcon = new Mock<IEarconPlayer>();
        earcon.Setup(p => p.StopLoopingAsync(It.IsAny<CancellationToken>())).Returns(ValueTask.CompletedTask);
        earcon.Setup(p => p.PlayAsync(It.IsAny<EarconId>(), It.IsAny<CancellationToken>())).Returns(ValueTask.CompletedTask);
        Services.AddSingleton(earcon.Object);
        var calls = 0;
        var disposed = 0;
        SpeechCapturePlaybackTimeoutFixture.AddStalledSpeechPlayback(
            Services, () => Interlocked.Increment(ref calls), () => Interlocked.Increment(ref disposed));
        var failures = 0;
        using var subscription = messageBus.Subscribe<SpeechCaptureFailed>(_ =>
        {
            Interlocked.Increment(ref failures);
            return ValueTask.CompletedTask;
        });
        using var transcript = Render<SpeechCaptureTextToSpeechAnnouncer>();
        using var errorCue = Render<SpeechCaptureErrorEarconSubscriber>();
        using var alert = Render<SpeechCaptureFailureAnnouncer>();

        await messageBus.PublishAsync(new SpeechCaptureStopped("de", "Synthetic transcript"));
        await settled.Task.WaitAsync(TimeSpan.FromSeconds(5));

        alert.WaitForAssertion(() =>
        {
            Assert.Equal(2, loggedErrors.Count);
            Assert.All(loggedErrors, error => Assert.IsType<SpeechErrorException>(error));
            Assert.Equal(2, Volatile.Read(ref calls));
            Assert.Equal(2, Volatile.Read(ref disposed));
            Assert.Equal(1, Volatile.Read(ref failures));
            earcon.Verify(p => p.PlayAsync(EarconId.ValidationAsrFail, It.IsAny<CancellationToken>()), Times.Exactly(3));
            Assert.False(string.IsNullOrWhiteSpace(alert.Find("[role=alert]").TextContent));
        }, TimeSpan.FromSeconds(5));
    }
}

internal static class SpeechCapturePlaybackTimeoutFixture
{
    public static void AddStalledSpeechPlayback(IServiceCollection services, Action onCall, Action onDispose)
    {
        var timeout = TimeSpan.FromMilliseconds(50);
        var clock = new FakeTimeProvider();
        services.AddSpeechGrpcInfrastructure(timeout, EarconId.ValidationAsrFail);
        services.Replace(ServiceDescriptor.Scoped<TextToSpeechPlaybackRunner>(provider => new(
            provider.GetRequiredService<TextToSpeechStreamClient>(),
            provider.GetRequiredService<TextToSpeechPcmStreamPlayer>(),
            provider.GetRequiredService<TextToSpeechEarconFeedback>(),
            provider.GetRequiredService<TextToSpeechPlaybackLifetime>(),
            timeout,
            provider.GetService<ILogger<TextToSpeechPlaybackRunner>>())
        {
            TimeProvider = clock
        }));
        AddStalledSpeechStream(services, onCall, onDispose, () => clock.Advance(timeout));
    }

    private static void AddStalledSpeechStream(
        IServiceCollection services, Action onCall, Action onDispose, Action onRead)
    {
        var reader = new Mock<IAsyncStreamReader<AudioResponse>>(MockBehavior.Strict);
        reader.Setup(r => r.MoveNext(It.IsAny<CancellationToken>())).Returns(async (CancellationToken token) =>
        {
            var pendingRead = Task.Delay(Timeout.Infinite, token);
            onRead();
            await pendingRead;
            return false;
        });
        var grpc = new Mock<Sprechen.Proto.Speech.SpeechClient>(MockBehavior.Strict, new Mock<CallInvoker>().Object);
        grpc.Setup(c => c.TextToSpeechToStream(It.IsAny<TextRequest>(), It.IsAny<Metadata>(), It.IsAny<DateTime?>(), It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                onCall();
                return new AsyncServerStreamingCall<AudioResponse>(reader.Object, Task.FromResult(new Metadata()),
                    () => Status.DefaultSuccess, () => new Metadata(), onDispose);
            });
        services.AddSingleton(grpc.Object);
    }
}

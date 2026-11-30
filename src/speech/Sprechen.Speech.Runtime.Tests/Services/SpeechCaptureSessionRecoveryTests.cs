using Bunit;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using static Sprechen.Speech.Runtime.Tests.Services.SpeechCaptureClientTestSetup;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(nameof(SpeechCaptureSessionCoordinatorTestCollection))]
public sealed class SpeechCaptureSessionRecoveryTests : TestContext
{
    [Fact]
    public async Task EnsureSessionStartedAsync_WhenPreviousSessionFaulted_RestartsMicrophoneSession()
    {
        JSInterop.Setup<MicrophoneAcquisitionDto>("micRecorder.acquire", _ => true).SetResult(new MicrophoneAcquisitionDto { SessionId = "1" });
        JSInterop.Setup<string>("micRecorder.connect", _ => true).SetResult("audio/pcm;rate=16000");
        JSInterop.SetupVoid("micRecorder.disconnect", _ => true).SetVoidResult();

        await using var firstRecording = CreateInjectedRecording();
        await using var secondRecording = CreateInjectedRecording();

        var microphoneRecorder = new Mock<IMicrophoneRecorder>(MockBehavior.Strict);
        microphoneRecorder
            .Setup(recorder => recorder.RequestAccessAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var recordings = new Queue<IMicrophoneRecording>([firstRecording, secondRecording]);
        var startCount = 0;
        microphoneRecorder
            .Setup(recorder => recorder.StartAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                startCount++;
                return recordings.Dequeue();
            });

        var failures = new List<Exception>();
        var failureSignal = new TaskCompletionSource<Exception>(TaskCreationOptions.RunContinuationsAsynchronously);
        var coordinator = new SpeechCaptureSessionCoordinator(
            microphoneRecorder.Object,
            new InMemorySpeechSampleRing(maxLookbackMs: 5_000),
            new SpeechAudioMimeTypeResolver(),
            NullLogger<SpeechCaptureSessionCoordinator>.Instance);

        try
        {
            await coordinator.RequestMicrophoneAccessAsync(CancellationToken.None);
            var firstSession = await coordinator.EnsureSessionStartedAsync(
                static (_, _) => Task.CompletedTask,
                exception =>
                {
                    failures.Add(exception);
                    failureSignal.TrySetResult(exception);
                },
                CancellationToken.None);

            firstRecording.OnError("boom");
            var failure = await failureSignal.Task.WaitAsync(TimeSpan.FromSeconds(5));

            SpeechCaptureSessionHandle secondSession = default;
            var restartDeadline = DateTimeOffset.UtcNow + TimeSpan.FromSeconds(5);
            while (startCount < 2 && DateTimeOffset.UtcNow < restartDeadline)
            {
                secondSession = await coordinator.EnsureSessionStartedAsync(
                    static (_, _) => Task.CompletedTask,
                    exception =>
                    {
                        failures.Add(exception);
                        failureSignal.TrySetResult(exception);
                    },
                    CancellationToken.None);

                if (startCount < 2)
                {
                    await Task.Delay(TimeSpan.FromMilliseconds(10));
                }
            }

            Assert.Equal(SpeechAudioMimeType.Pcm, firstSession.MimeType);
            Assert.Equal(SpeechAudioMimeType.Pcm, secondSession.MimeType);
            Assert.Single(failures);
            Assert.Equal("boom", failure.Message);
            microphoneRecorder.Verify(recorder => recorder.StartAsync(It.IsAny<CancellationToken>()), Times.Exactly(2));
        }
        finally
        {
            await coordinator.StopAsync(static _ => { }, CancellationToken.None);
            coordinator.Dispose();
        }
    }
}

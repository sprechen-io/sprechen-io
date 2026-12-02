using Moq;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.LexicalWakeListenerTestContext;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.LexicalWakeListenerTestCoordinator;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.LexicalWakeListenerTestParameters;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(LexicalWakeListenerCoordinatorTests))]
public sealed class LexicalWakeListenerAcousticCancellationTests
{
    [Fact]
    public async Task RunAsync_WhenCallerCancelsDuringAcousticScoring_PropagatesCancellationWithoutWakeSideEffects()
    {
        using var caller = new CancellationTokenSource();
        var scorerEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var parameters = BuildAcousticParameters(new WakeWordInventory(["Okay"], []));
        var scorer = new Mock<IAcousticWakeWordScorer>(MockBehavior.Strict);
        scorer.Setup(candidate => candidate.ScoreAsync(parameters.DetectorConfiguration, caller.Token))
            .Returns(ScoreUntilCancelledAsync(scorerEntered, caller.Token));

        var (context, _) = CreateContext(new QueuedSpeechInputClient(), scorer.Object);
        var runtime = CreateWakeRuntimeContext(context);
        var signals = new Mock<ISpeechInteractionSignals>();
        var telemetry = new Mock<IWakeWordTelemetrySink>();
        var outcomeSink = new Mock<IWakeRuntimeOutcomeSink>();
        var cancellationContext = new WakeRuntimeContext(runtime.Detection, runtime.Capture, new(
            signals.Object,
            playback: new(runtime.EarconPlayer, runtime.TextToSpeechPlayer),
            guidance: new(runtime.RecoveryGuidance, runtime.MicrophoneAvailabilityGuidance),
            diagnostics: new(telemetry.Object)));

        var waitLimit = TimeSpan.FromSeconds(10);
        var listening = CreateLoop().RunAsync(cancellationContext, outcomeSink.Object, parameters, caller.Token).AsTask();
        try
        {
            await scorerEntered.Task.WaitAsync(waitLimit);
        }
        finally
        {
            caller.Cancel();
        }

        var exception = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => listening.WaitAsync(waitLimit));
        Assert.Equal(caller.Token, exception.CancellationToken);
        signals.VerifyNoOtherCalls();
        telemetry.VerifyNoOtherCalls();
        outcomeSink.VerifyNoOtherCalls();
    }

    private static async IAsyncEnumerable<AcousticWakeWordScoreFrame> ScoreUntilCancelledAsync(
        TaskCompletionSource scorerEntered,
        CancellationToken callerToken)
    {
        var cancelled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var registration = callerToken.Register(() => cancelled.TrySetCanceled(callerToken));
        scorerEntered.SetResult();
        await cancelled.Task;
        yield break;
    }
}

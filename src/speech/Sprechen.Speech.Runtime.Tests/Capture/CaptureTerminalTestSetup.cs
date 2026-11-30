using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Sprechen.Speech.Runtime.Tests.Services;

namespace Sprechen.Speech.Runtime.Tests.Capture;

internal static class CaptureTerminalTestSetup
{
    internal const string ArmedTrace =
        "speech-capture: capture armed mode=ActivationListening startContext=CleanListening";

    internal static readonly TimeSpan PatientLivenessWindow = TimeSpan.FromSeconds(30);
    internal static readonly TimeSpan TerminalWait = TimeSpan.FromSeconds(5);

    internal static PcmSpeechCaptureSegmenter CreateSlotSegmenter()
        => new(
            SpeechAudioMimeType.Pcm,
            silenceDebounceMs: 20,
            ActiveCaptureCoordinatorTestSetup.CreateFastSegmenterOptions());

    internal static ActiveCaptureSlot ArmListeningSlot(ActiveCaptureSlotStore store, long attemptId = 0)
        => store.Arm(
            CreateSlotSegmenter(),
            SpeechCaptureModeBehavior.For(SpeechCaptureMode.Listening),
            attemptId: attemptId);

    internal static void FailThenAbort(
        Action<Exception> fail,
        Action<CaptureCancellationKind, CancellationToken> cancel,
        Exception failure)
    {
        fail(failure);
        cancel(CaptureCancellationKind.Abort, CancellationToken.None);
    }

    internal static void CancelThenFail(
        Action<CaptureCancellationKind, CancellationToken> cancel,
        Action<Exception> fail,
        CaptureCancellationKind kind,
        CancellationToken cancellationToken)
    {
        cancel(kind, cancellationToken);
        fail(new InvalidOperationException("late failure"));
    }

    internal static Task WaitForSlotTerminalAsync(CaptureSlot slot)
        => slot.CaptureTask.WaitAsync(TerminalWait);

    internal static async Task AssertSlotFailedWithAsync(CaptureSlot slot, InvalidOperationException failure)
    {
        var actual = await Assert.ThrowsAsync<InvalidOperationException>(() => WaitForSlotTerminalAsync(slot));
        Assert.Same(failure, actual);
    }

    internal static Task AssertSlotCanceledAsync(CaptureSlot slot)
        => Assert.ThrowsAsync<TaskCanceledException>(() => WaitForSlotTerminalAsync(slot));

    internal static async Task<string> ObserveTerminalAsync(Task<CapturedSpeechAudio> capture)
    {
        try
        {
            await capture.WaitAsync(TerminalWait);
            return "completed";
        }
        catch (Exception exception)
        {
            // Die Ausnahme ist hier das erwartete Ergebnis; für den Vergleich genügt ihr Typname.
            return exception.GetType().Name;
        }
    }

    internal static Task<CapturedSpeechAudio> StartSingleAttemptCapture(
        SpeechCaptureActiveCaptureCoordinator coordinator,
        CancellationToken cancellationToken)
        => coordinator.CaptureAsync(
            SpeechAudioMimeType.Pcm,
            silenceDebounceMs: 20,
            SpeechCaptureStartContext.CleanListening,
            SpeechCaptureModeBehavior.For(SpeechCaptureMode.ActivationListening),
            initialSilenceTimeout: null,
            cancellationToken);

    internal static Task<CapturedSpeechAudio> StartSegmentCapture(
        ActiveSegmentCoordinator coordinator,
        CancellationToken cancellationToken)
        => coordinator.CaptureNextSegmentAsync(
            SpeechAudioMimeType.Pcm,
            silenceDebounceMs: 20,
            SpeechCaptureStartContext.CleanListening,
            SpeechCaptureModeBehavior.For(SpeechCaptureMode.ActivationListening),
            cancellationToken);

    internal static SpeechCaptureActiveCaptureCoordinator CreateSingleAttemptCoordinator(
        IBrowserDebugConsole browserDebugConsole,
        ICaptureDiagnosticsReporter reporter,
        out InMemorySpeechSampleRing ring)
    {
        ring = new InMemorySpeechSampleRing(maxLookbackMs: 5_000);
        return ActiveCaptureCoordinatorTestFactory.Create(
            new Mock<IUserSpeechBargeInHandler>(MockBehavior.Strict).Object,
            new ActiveCaptureTrace(
                browserDebugConsole,
                NullLogger<SpeechCaptureActiveCaptureCoordinator>.Instance,
                reporter),
            CreateSegmenterFactory(),
            ring,
            new StubMicGateState(isHardOff: false),
            speechAmplitudeThresholdResolver: null,
            Options.Create(new SpeechCaptureClientOptions
            {
                ChunkArrivalLivenessTimeout = PatientLivenessWindow,
            }));
    }

    internal static ActiveSegmentCoordinator CreateSegmentCoordinator(
        IBrowserDebugConsole browserDebugConsole,
        TimeSpan livenessWindow,
        out InMemorySpeechSampleRing ring)
    {
        ring = new InMemorySpeechSampleRing(maxLookbackMs: 5_000);
        return new ActiveSegmentCoordinator(
            CreateSegmenterFactory(),
            ring,
            browserDebugConsole,
            Options.Create(new SpeechCaptureClientOptions { ChunkArrivalLivenessTimeout = livenessWindow }));
    }

    private static SpeechCaptureSegmenterFactory CreateSegmenterFactory()
        => ActiveCaptureCoordinatorTestFactory.CreateSegmenterFactory(
            new SpeechCaptureClientOptions(),
            new PcmSpeechCaptureSegmenterOptions
            {
                SpeechStartConfirmation = TimeSpan.FromMilliseconds(40),
                TailSilence = TimeSpan.FromMilliseconds(20),
                MaxInitialSilence = TimeSpan.FromSeconds(30),
            });
}

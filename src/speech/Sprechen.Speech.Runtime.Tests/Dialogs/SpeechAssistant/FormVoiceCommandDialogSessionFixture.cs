namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandDialogSessionFixture
{
    // Die lokale Stillstandsgrenze lässt bei gemeinsam ausgeführten Dialogtests Spielraum für Lastschwankungen.
    internal static readonly TimeSpan DialogExecutionTimeout = TimeSpan.FromSeconds(15);

    internal static FormVoiceCommandSessionLifecycle CreateLifecycle(
        IEvaluationTelemetry telemetry,
        ISpeechCaptureFeedback speechCaptureFeedback,
        IFormDialogRuntimeFactory runtimeFactory,
        FormVoiceCommandSessionSurfacePublisher surfacePublisher,
        IFormVoiceCommandSpeechService speechService,
        IEarconPlayer earconPlayer)
        => new(
            telemetry,
            telemetry,
            speechCaptureFeedback,
            runtimeFactory,
            surfacePublisher,
            new FormVoiceCommandTerminalFeedbackOwner(
                speechService,
                earconPlayer,
                new FormVoiceCommandTerminalWorkLifetime()));

    internal static async Task EnqueueUtterancesAsync(QueuedSpeechInputClient client, int count)
    {
        for (var i = 0; i < count; i++)
        {
            await client.EnqueueRecordingAsync(new CapturedSpeechAudio(SpeechAudioMimeType.Pcm, new[] { new byte[] { 1, 2 } }));
        }
    }

    internal static Func<CancellationToken, Task<CapturedSpeechAudio>> CreateRecoverableCaptureFaultStep(
        string recoverableCaptureFailureKind)
    {
        return recoverableCaptureFailureKind switch
        {
            "stream-stalled" => _ => Task.FromException<CapturedSpeechAudio>(new SpeechCaptureStreamStalledException()),
            "session-ended" => _ => Task.FromException<CapturedSpeechAudio>(new SpeechCaptureSessionEndedException()),
            _ => throw new ArgumentOutOfRangeException(nameof(recoverableCaptureFailureKind)),
        };
    }
}

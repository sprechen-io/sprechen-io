using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Sprechen.Contracts.FormSurfaces;
using ReferenceFormDefinitionBuilder = Sprechen.Contracts.FormSurfaces.FormSurfaceDefinitionBuilder;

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
            await client.Queue.EnqueueRecordingAsync(new CapturedSpeechAudio(SpeechAudioMimeType.Pcm, new[] { new byte[] { 1, 2 } }));
        }
    }

    internal static async Task EnqueueUtterancesAsync(QueuedSpeechInputClient client, params string[] transcripts)
        => await EnqueueUtterancesAsync(client, transcripts.Length, transcripts);

    internal static async Task EnqueueUtterancesAsync(
        QueuedSpeechInputClient client,
        int recordingCount,
        params string[] transcripts)
    {
        await EnqueueUtterancesAsync(client, recordingCount);

        foreach (var transcript in transcripts)
        {
            client.Queue.EnqueueTranscript(transcript);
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

    internal static FormVoiceCommandSessionRunner CreateRunner(
        ISpeechCaptureFeedback messageBus,
        IEvaluationTelemetry telemetry,
        IFormVoiceCommandSpeechService speechService,
        IFormVoiceCommandPromptService promptService,
        IFormVoiceCommandSubmissionService submissionService,
        IFormVoiceCommandGlobalCommandRouter router)
    {
        var earconPlayer = Mock.Of<IEarconPlayer>();
        var closingReviewTurnFlow = new FormClosingReviewTurnFlow(
            speechService,
            new FormVoiceCommandGlobalCommandExecutionService(telemetry, router));
        var fieldHandler = FormVoiceCommandFieldInteractionTestFactory.CreateForDialog(telemetry, speechService, router);
        var runtimeFactory = new FormDialogRuntimeFactory(FormFieldAccumulationTestFactory.CreateParser());
        var sessionResultFactory = new FormVoiceCommandSessionResultFactory();
        var surfacePublisher = new FormVoiceCommandSessionSurfacePublisher(
            new ReferenceFormDefinitionBuilder(),
            new SpeechAssistantFormSurfacePublication(
                new FormSurfaceSnapshotAssembler(),
                new SpeechAssistantFormSurfaceStore()));
        var sessionLifecycle = CreateLifecycle(
            telemetry,
            messageBus,
            runtimeFactory,
            surfacePublisher,
            speechService,
            earconPlayer);
        return new FormVoiceCommandSessionRunner(
            sessionLifecycle,
            surfacePublisher,
            new FormVoiceCommandFieldCoordinator(
                promptService,
                submissionService,
                fieldHandler,
                surfacePublisher,
                sessionResultFactory,
                closingReviewTurnFlow),
            sessionResultFactory,
            NullLogger<FormVoiceCommandSessionRunner>.Instance);
    }
}

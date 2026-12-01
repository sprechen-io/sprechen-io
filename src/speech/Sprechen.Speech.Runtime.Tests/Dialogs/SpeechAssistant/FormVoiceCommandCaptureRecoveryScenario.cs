using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandCaptureRecoveryContracts;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogArrangementFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogCatalogFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogExecutionFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogSessionFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandSingleFieldContracts;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal sealed class FormVoiceCommandCaptureRecoveryScenario(
    FormVoiceCommandDialog dialog,
    ScriptedSpeechInputClient speechClient,
    RecordingTextToSpeechPlayer textToSpeech,
    string applicationId,
    string? formId)
{
    internal ScriptedSpeechInputClient SpeechClient { get; } = speechClient;
    internal RecordingTextToSpeechPlayer TextToSpeech { get; } = textToSpeech;

    internal static async Task<FormVoiceCommandCaptureRecoveryScenario> ArrangeSingleFieldCaptureAsync(
        VoiceDialogSettings settings,
        IEvaluationTelemetry telemetry,
        Func<SpeechInputScript, Task> planCapture,
        bool useNoOpMessageBus = false)
    {
        var (dialog, client, tts, _, _) = await ArrangeScriptedDialogAsync(
            () => (new FixedFormsCatalogDataClient(CreateCatalogWithSettings(settings, CreateOneFieldApplication())),
                new FixedMdaFormContractDataClient(CreateOneFieldContract())),
            planCapture,
            _ => telemetry,
            useNoOpMessageBus ? new NoOpClientMessageBus().Signals : null);
        return new(dialog, client, tts, "one-field", formId: null);
    }

    internal static async Task<FormVoiceCommandCaptureRecoveryScenario> ArrangeGroupBoundaryCaptureAsync(
        IEvaluationTelemetry telemetry,
        Func<SpeechInputScript, Task> planCapture)
    {
        var (dialog, client, tts, _, _) = await ArrangeScriptedDialogAsync(
            () =>
            {
                var contract = CreateTwoGroupEnumBoundaryContract();
                var catalog = CreateCatalogWithSettings(
                    new VoiceDialogSettings { MaxRetries = 0 },
                    CreateCatalogForContract(contract).Applications[0]);
                return (new FixedFormsCatalogDataClient(catalog), new MapMdaFormContractDataClient([contract]));
            },
            planCapture,
            _ => telemetry);
        return new(dialog, client, tts, "boundary-form", "boundary-form");
    }

    internal static Task<FormVoiceCommandCaptureRecoveryScenario> ArrangeDigitsCaptureAsync(Func<SpeechInputScript, Task> planCapture)
        => ArrangeInputModeCaptureAsync(CreateDigitFriendlyInputModeContract(InputModes.Voice, InputModes.Digits), planCapture);

    internal static Task<FormVoiceCommandCaptureRecoveryScenario> ArrangeDigitsRecoveryAsync(
        string recoverableCaptureFailureKind,
        string[] fieldTranscripts)
        => ArrangeInputModeRecoveryAsync(
            CreateDigitFriendlyInputModeContract(InputModes.Voice, InputModes.Digits),
            recoverableCaptureFailureKind,
            fieldTranscripts);

    internal static Task<FormVoiceCommandCaptureRecoveryScenario> ArrangeSpellingRecoveryAsync(
        string recoverableCaptureFailureKind,
        string[] fieldTranscripts)
        => ArrangeInputModeRecoveryAsync(
            CreateInputModeContract(InputModes.Voice, InputModes.Spelling),
            recoverableCaptureFailureKind,
            fieldTranscripts);

    private static Task<FormVoiceCommandCaptureRecoveryScenario> ArrangeInputModeRecoveryAsync(
        FormContract contract,
        string recoverableCaptureFailureKind,
        string[] fieldTranscripts)
        => ArrangeInputModeCaptureAsync(
            contract,
            script => EnqueueInputModeRecoveryScriptAsync(
                script, recoverableCaptureFailureKind, fieldTranscripts, closingTranscript: "absenden"));

    internal static async Task<FormVoiceCommandCaptureRecoveryScenario> ArrangeInputModeCaptureAsync(
        FormContract contract,
        Func<SpeechInputScript, Task> planCapture)
    {
        var (dialog, client, tts, _, _) = await ArrangeScriptedDialogAsync(
            () => (new FixedFormsCatalogDataClient(CreateOneFieldDefinitions()), new FixedMdaFormContractDataClient(contract)),
            planCapture,
            CreateRecordingTelemetry);
        return new(dialog, client, tts, "one-field", formId: null);
    }

    internal Task<VoiceCommandDialogResult> ExecuteAsync()
        => ExecuteEmptySessionAsync(dialog, "de", applicationId, formId);

    internal Task<VoiceCommandDialogResult> ExecuteWithTimeoutAsync(
        string scenarioName,
        bool includeSpeechToTextCallCount = false)
        => RunDialogWithTimeoutAsync(dialog, applicationId, formId, TextToSpeech, prompts =>
        {
            var counts = $"RecordCallCount={SpeechClient.RecordCallCount}";
            if (includeSpeechToTextCallCount)
            {
                counts += $", SpeechToTextCallCount={SpeechClient.SpeechToTextCallCount}";
            }

            return $"{scenarioName} dialog timed out. {counts}, Prompts={prompts}";
        });

    internal static async Task EnqueuePcmRecordingsAsync(SpeechInputScript script, int count, byte[]? audio = null)
    {
        for (var i = 0; i < count; i++)
        {
            await script.EnqueueRecordStepAsync(_ => Task.FromResult(
                new CapturedSpeechAudio(SpeechAudioMimeType.Pcm, [audio?.ToArray() ?? [1, 2]])));
        }
    }

    internal static async Task EnqueuePcmUtterancesAsync(SpeechInputScript script, int recordingCount, params string[] transcripts)
    {
        await EnqueuePcmRecordingsAsync(script, recordingCount);

        foreach (var transcript in transcripts)
        {
            script.EnqueueTranscript(transcript);
        }
    }

    internal static async Task EnqueueInputModeRecoveryScriptAsync(
        SpeechInputScript script,
        string recoverableCaptureFailureKind,
        string[] fieldTranscripts,
        string closingTranscript)
    {
        var recoverableFaultStep = CreateRecoverableCaptureFaultStep(recoverableCaptureFailureKind);

        await EnqueuePcmRecordingsAsync(script, 2);
        await script.EnqueueRecordStepAsync(recoverableFaultStep);
        await script.EnqueueRecordStepAsync(recoverableFaultStep);
        await EnqueuePcmUtterancesAsync(script, 3, fieldTranscripts);
        await EnqueuePcmUtterancesAsync(script, 1, closingTranscript);
    }

    internal static async Task EnqueueSingleFieldRecoveryAsync(
        SpeechInputScript script,
        Func<CancellationToken, Task<CapturedSpeechAudio>> firstCapture,
        byte[] fieldAudio)
    {
        await script.EnqueueRecordStepAsync(firstCapture);
        await EnqueuePcmRecordingsAsync(script, 2, fieldAudio);
        script.EnqueueTranscript("Max");
        script.EnqueueTranscript("übernehmen");
        await EnqueuePcmUtterancesAsync(script, 1, "absenden");
    }
}

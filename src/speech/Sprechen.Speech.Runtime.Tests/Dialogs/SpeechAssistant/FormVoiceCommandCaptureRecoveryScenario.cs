using System.Collections.Immutable;
using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandCaptureRecoveryContracts;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogCatalogFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogSessionFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogTelemetryFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandSingleFieldContracts;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal sealed class FormVoiceCommandCaptureRecoveryScenario(
    ISpeechInteractionSignals messageBus,
    FormsCatalog catalog,
    IMdaFormContractDataClient formContracts,
    string applicationId = "one-field",
    string? formId = null)
{
    private readonly FixedFormsCatalogDataClient _catalog = new(catalog);

    internal ScriptedSpeechInputClient SpeechClient { get; } = new();
    internal SpeechInputScript Script => SpeechClient.Script;
    internal RecordingTextToSpeechPlayer TextToSpeech { get; } = new();

    internal static FormVoiceCommandCaptureRecoveryScenario CreateSingleField(
        VoiceDialogSettings settings,
        bool useNoOpMessageBus = false)
        => new(
            useNoOpMessageBus
                ? new NoOpClientMessageBus().Signals
                : new SynchronousClientMessageBus().Signals,
            CreateCatalogWithSettings(settings, CreateOneFieldApplication()),
            new FixedMdaFormContractDataClient(CreateOneFieldContract()));

    internal static FormVoiceCommandCaptureRecoveryScenario CreateAtGroupBoundary()
    {
        var contract = CreateTwoGroupEnumBoundaryContract();
        var catalog = CreateCatalogWithSettings(
            new VoiceDialogSettings { MaxRetries = 0 },
            CreateCatalogForContract(contract).Applications[0]);

        return new FormVoiceCommandCaptureRecoveryScenario(
            new SynchronousClientMessageBus().Signals,
            catalog,
            new MapMdaFormContractDataClient([contract]),
            applicationId: "boundary-form",
            formId: "boundary-form");
    }

    internal static FormVoiceCommandCaptureRecoveryScenario CreateForDigits()
        => CreateForInputMode(CreateDigitFriendlyInputModeContract(InputModes.Voice, InputModes.Digits));

    internal static FormVoiceCommandCaptureRecoveryScenario CreateForSpelling()
        => CreateForInputMode(CreateInputModeContract(InputModes.Voice, InputModes.Spelling));

    private static FormVoiceCommandCaptureRecoveryScenario CreateForInputMode(FormContract contract)
        => new(
            new SynchronousClientMessageBus().Signals,
            CreateOneFieldDefinitions(),
            new FixedMdaFormContractDataClient(contract));

    internal static IEvaluationTelemetry CreateRecordingTelemetry()
        => new RecordingEvaluationTelemetry(CreateTelemetry(new StructuredCapturingLogger<EvaluationTelemetry>()));

    internal ValueTask EnqueuePcmRecordingAsync()
        => Script.EnqueueRecordStepAsync(_ => Task.FromResult(
            new CapturedSpeechAudio(SpeechAudioMimeType.Pcm, new[] { new byte[] { 1, 2 } })));

    internal async Task EnqueueInputModeRecoveryScriptAsync(
        string recoverableCaptureFailureKind,
        string[] fieldTranscripts,
        string closingTranscript)
    {
        var recoverableFaultStep = CreateRecoverableCaptureFaultStep(recoverableCaptureFailureKind);

        await EnqueuePcmRecordingAsync();
        await EnqueuePcmRecordingAsync();
        await Script.EnqueueRecordStepAsync(recoverableFaultStep);
        await Script.EnqueueRecordStepAsync(recoverableFaultStep);
        await EnqueuePcmRecordingAsync();
        await EnqueuePcmRecordingAsync();
        await EnqueuePcmRecordingAsync();

        foreach (var transcript in fieldTranscripts)
        {
            Script.EnqueueTranscript(transcript);
        }

        await EnqueuePcmRecordingAsync();
        Script.EnqueueTranscript(closingTranscript);
    }

    internal async Task EnqueueNameAndConfirmationAsync()
    {
        await Script.EnqueueRecordStepAsync(_ => Task.FromResult(new CapturedSpeechAudio(SpeechAudioMimeType.Pcm, [new byte[] { 1 }])));
        await Script.EnqueueRecordStepAsync(_ => Task.FromResult(new CapturedSpeechAudio(SpeechAudioMimeType.Pcm, [new byte[] { 1 }])));
        Script.EnqueueTranscript("Max");
        Script.EnqueueTranscript("übernehmen");
    }

    internal Task<VoiceCommandDialogResult> ExecuteAsync(IEvaluationTelemetry telemetry)
    {
        var dialog = CreateDialog(messageBus, SpeechClient, TextToSpeech, _catalog, formContracts, telemetry);

        return dialog.ExecuteAsync(
            "de",
            applicationId,
            formId,
            SpeechAssistantApplicationSessionState.Empty,
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
            CancellationToken.None);
    }

    internal async Task<VoiceCommandDialogResult> ExecuteWithTimeoutAsync(
        IEvaluationTelemetry telemetry,
        string scenarioName,
        bool includeSpeechToTextCallCount = false)
    {
        var executionTask = ExecuteAsync(telemetry);
        var completedTask = await Task.WhenAny(executionTask, Task.Delay(DialogExecutionTimeout));
        if (!ReferenceEquals(executionTask, completedTask))
        {
            var prompts = string.Join(" || ", TextToSpeech.Calls.Select(call => call.Text));
            var counts = $"RecordCallCount={SpeechClient.RecordCallCount}";
            if (includeSpeechToTextCallCount)
            {
                counts += $", SpeechToTextCallCount={SpeechClient.SpeechToTextCallCount}";
            }

            throw new Xunit.Sdk.XunitException($"{scenarioName} dialog timed out. {counts}, Prompts={prompts}");
        }

        return await executionTask;
    }
}

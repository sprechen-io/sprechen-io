using Sprechen.Mda.Contracts.V1;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogCatalogFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogSessionFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogTelemetryFixture;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandDialogArrangementFixture
{
    internal sealed record DialogArrangement(
        FormVoiceCommandDialog Dialog,
        QueuedSpeechInputClient SpeechClient,
        RecordingTextToSpeechPlayer TextToSpeech,
        RecordingEvaluationTelemetry Telemetry,
        StructuredCapturingLogger<EvaluationTelemetry> TelemetryLogger);

    internal static Task<DialogArrangement> ArrangeOneFieldDialogAsync(
        Func<FormContract> createContract,
        int recordingCount,
        params string[] transcripts)
        => ArrangeOneFieldDialogAsync(
            createContract, client => EnqueueUtterancesAsync(client, recordingCount, transcripts));

    internal static Task<DialogArrangement> ArrangeOneFieldDialogAsync(
        Func<FormContract> createContract,
        Func<QueuedSpeechInputClient, Task> enqueueUtterances)
        => ArrangeDialogAsync(
            () => (new FixedFormsCatalogDataClient(CreateOneFieldDefinitions()),
                new FixedMdaFormContractDataClient(createContract())),
            enqueueUtterances);

    internal static Task<DialogArrangement> ArrangeContractDialogAsync(
        FormContract contract,
        int recordingCount,
        params string[] transcripts)
        => ArrangeDialogAsync(
            () => (new FixedFormsCatalogDataClient(CreateCatalogForContract(contract)),
                new MapMdaFormContractDataClient([contract])),
            client => EnqueueUtterancesAsync(client, recordingCount, transcripts));

    private static async Task<DialogArrangement> ArrangeDialogAsync(
        Func<(IFormsCatalogDataClient Catalog, IMdaFormContractDataClient Contracts)> createDataClients,
        Func<QueuedSpeechInputClient, Task> enqueueUtterances)
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var (catalog, contracts) = createDataClients();
        var telemetryLogger = new StructuredCapturingLogger<EvaluationTelemetry>();
        var telemetry = new RecordingEvaluationTelemetry(CreateTelemetry(telemetryLogger));

        await enqueueUtterances(speechClient);

        var dialog = CreateDialog(messageBus.Signals, speechClient, tts, catalog, contracts, telemetry);
        return new DialogArrangement(dialog, speechClient, tts, telemetry, telemetryLogger);
    }
}

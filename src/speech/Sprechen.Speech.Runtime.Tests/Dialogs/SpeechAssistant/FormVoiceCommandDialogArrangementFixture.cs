using Sprechen.Mda.Contracts.V1;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogCatalogFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogSessionFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogTelemetryFixture;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandDialogArrangementFixture
{
    internal sealed record DialogArrangement<TTelemetry>(
        FormVoiceCommandDialog Dialog,
        QueuedSpeechInputClient SpeechClient,
        RecordingTextToSpeechPlayer TextToSpeech,
        TTelemetry Telemetry,
        StructuredCapturingLogger<EvaluationTelemetry> TelemetryLogger)
        where TTelemetry : IEvaluationTelemetry;

    internal static Task<DialogArrangement<RecordingEvaluationTelemetry>> ArrangeOneFieldDialogAsync(
        Func<FormContract> createContract,
        int recordingCount,
        params string[] transcripts)
        => ArrangeOneFieldDialogAsync(
            createContract, client => EnqueueUtterancesAsync(client, recordingCount, transcripts));

    internal static Task<DialogArrangement<RecordingEvaluationTelemetry>> ArrangeOneFieldDialogAsync(
        Func<FormContract> createContract,
        Func<QueuedSpeechInputClient, Task> enqueueUtterances)
        => ArrangeOneFieldDialogAsync(createContract, enqueueUtterances, CreateRecordingTelemetry);

    internal static Task<DialogArrangement<IEvaluationTelemetry>> ArrangeOneFieldDialogWithLoggedTelemetryAsync(
        Func<FormContract> createContract,
        int recordingCount,
        params string[] transcripts)
        => ArrangeOneFieldDialogAsync(
            createContract, client => EnqueueUtterancesAsync(client, recordingCount, transcripts), CreateTelemetry);

    private static Task<DialogArrangement<TTelemetry>> ArrangeOneFieldDialogAsync<TTelemetry>(
        Func<FormContract> createContract,
        Func<QueuedSpeechInputClient, Task> enqueueUtterances,
        Func<StructuredCapturingLogger<EvaluationTelemetry>, TTelemetry> createTelemetry)
        where TTelemetry : IEvaluationTelemetry
        => ArrangeDialogAsync(
            () => (new FixedFormsCatalogDataClient(CreateOneFieldDefinitions()),
                new FixedMdaFormContractDataClient(createContract())),
            enqueueUtterances,
            createTelemetry);

    internal static Task<DialogArrangement<RecordingEvaluationTelemetry>> ArrangeContractDialogAsync(
        FormContract contract,
        int recordingCount,
        params string[] transcripts)
        => ArrangeDialogAsync(
            () => (new FixedFormsCatalogDataClient(CreateCatalogForContract(contract)),
                new MapMdaFormContractDataClient([contract])),
            client => EnqueueUtterancesAsync(client, recordingCount, transcripts),
            CreateRecordingTelemetry);

    private static RecordingEvaluationTelemetry CreateRecordingTelemetry(
        StructuredCapturingLogger<EvaluationTelemetry> logger)
        => new(CreateTelemetry(logger));

    private static async Task<DialogArrangement<TTelemetry>> ArrangeDialogAsync<TTelemetry>(
        Func<(IFormsCatalogDataClient Catalog, IMdaFormContractDataClient Contracts)> createDataClients,
        Func<QueuedSpeechInputClient, Task> enqueueUtterances,
        Func<StructuredCapturingLogger<EvaluationTelemetry>, TTelemetry> createTelemetry)
        where TTelemetry : IEvaluationTelemetry
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var (catalog, contracts) = createDataClients();
        var telemetryLogger = new StructuredCapturingLogger<EvaluationTelemetry>();
        var telemetry = createTelemetry(telemetryLogger);

        await enqueueUtterances(speechClient);

        var dialog = CreateDialog(messageBus.Signals, speechClient, tts, catalog, contracts, telemetry);
        return new DialogArrangement<TTelemetry>(dialog, speechClient, tts, telemetry, telemetryLogger);
    }
}

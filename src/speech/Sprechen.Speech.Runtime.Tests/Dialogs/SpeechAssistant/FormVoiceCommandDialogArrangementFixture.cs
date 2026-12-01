using Sprechen.Mda.Contracts.V1;
using Sprechen.Speech.Runtime.Tests.TestDoubles;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogCatalogFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogSessionFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogTelemetryFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.ShortFormDialogTestData;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandDialogArrangementFixture
{
    internal sealed record DialogArrangement<TSpeechClient, TTelemetry>(
        FormVoiceCommandDialog Dialog,
        TSpeechClient SpeechClient,
        RecordingTextToSpeechPlayer TextToSpeech,
        TTelemetry Telemetry,
        StructuredCapturingLogger<EvaluationTelemetry> TelemetryLogger)
        where TTelemetry : IEvaluationTelemetry;

    internal static Task<DialogArrangement<QueuedSpeechInputClient, RecordingEvaluationTelemetry>> ArrangeOneFieldDialogAsync(
        Func<FormContract> createContract,
        params string[] transcripts)
        => ArrangeOneFieldDialogAsync(createContract, transcripts.Length, transcripts);

    internal static Task<DialogArrangement<QueuedSpeechInputClient, RecordingEvaluationTelemetry>> ArrangeOneFieldDialogAsync(
        Func<FormContract> createContract,
        int recordingCount,
        params string[] transcripts)
        => ArrangeOneFieldDialogAsync(
            createContract, client => EnqueueUtterancesAsync(client, recordingCount, transcripts));

    internal static Task<DialogArrangement<QueuedSpeechInputClient, RecordingEvaluationTelemetry>> ArrangeOneFieldDialogAsync(
        Func<FormContract> createContract,
        Func<QueuedSpeechInputClient, Task> enqueueUtterances)
        => ArrangeOneFieldDialogAsync(createContract, enqueueUtterances, CreateRecordingTelemetry);

    internal static Task<DialogArrangement<QueuedSpeechInputClient, IEvaluationTelemetry>> ArrangeOneFieldDialogWithLoggedTelemetryAsync(
        Func<FormContract> createContract,
        int recordingCount,
        params string[] transcripts)
        => ArrangeOneFieldDialogAsync(
            createContract, client => EnqueueUtterancesAsync(client, recordingCount, transcripts), CreateTelemetry);

    internal static Task<DialogArrangement<QueuedSpeechInputClient, IEvaluationTelemetry>> ArrangeDialogWithLoggedTelemetryAsync(
        Func<(IFormsCatalogDataClient Catalog, IMdaFormContractDataClient Contracts)> createDataClients,
        params string[] transcripts)
        => ArrangeDialogAsync(
            new QueuedSpeechInputClient(), createDataClients,
            client => EnqueueUtterancesAsync(client, transcripts), CreateTelemetry);

    private static Task<DialogArrangement<QueuedSpeechInputClient, TTelemetry>> ArrangeOneFieldDialogAsync<TTelemetry>(
        Func<FormContract> createContract,
        Func<QueuedSpeechInputClient, Task> enqueueUtterances,
        Func<StructuredCapturingLogger<EvaluationTelemetry>, TTelemetry> createTelemetry)
        where TTelemetry : IEvaluationTelemetry
        => ArrangeOneFieldDialogAsync(new QueuedSpeechInputClient(), createContract, enqueueUtterances, createTelemetry);

    internal static Task<DialogArrangement<ScriptedSpeechInputClient, RecordingEvaluationTelemetry>> ArrangeScriptedOneFieldDialogAsync(
        Func<FormContract> createContract,
        Func<ScriptedSpeechInputClient, Task> enqueueUtterances)
        => ArrangeOneFieldDialogAsync(new ScriptedSpeechInputClient(), createContract, enqueueUtterances, CreateRecordingTelemetry);

    internal static Task<DialogArrangement<ScriptedSpeechInputClient, TTelemetry>> ArrangeScriptedDialogAsync<TTelemetry>(
        Func<(IFormsCatalogDataClient Catalog, IMdaFormContractDataClient Contracts)> createDataClients,
        Func<SpeechInputScript, Task> planCapture,
        Func<StructuredCapturingLogger<EvaluationTelemetry>, TTelemetry> createTelemetry,
        ISpeechInteractionSignals? signals = null)
        where TTelemetry : IEvaluationTelemetry
        => ArrangeDialogAsync(
            new ScriptedSpeechInputClient(), createDataClients, client => planCapture(client.Script), createTelemetry, signals);

    private static Task<DialogArrangement<TSpeechClient, TTelemetry>> ArrangeOneFieldDialogAsync<TSpeechClient, TTelemetry>(
        TSpeechClient speechClient,
        Func<FormContract> createContract,
        Func<TSpeechClient, Task> enqueueUtterances,
        Func<StructuredCapturingLogger<EvaluationTelemetry>, TTelemetry> createTelemetry)
        where TSpeechClient : ISpeechInputClient
        where TTelemetry : IEvaluationTelemetry
        => ArrangeDialogAsync(
            speechClient,
            () => (new FixedFormsCatalogDataClient(CreateOneFieldDefinitions()), new FixedMdaFormContractDataClient(createContract())),
            enqueueUtterances,
            createTelemetry);

    internal static Task<DialogArrangement<QueuedSpeechInputClient, RecordingEvaluationTelemetry>> ArrangeContractDialogAsync(
        FormContract contract,
        int recordingCount,
        params string[] transcripts)
        => ArrangeContractDialogAsync(contract, client => EnqueueUtterancesAsync(client, recordingCount, transcripts));

    internal static Task<DialogArrangement<QueuedSpeechInputClient, RecordingEvaluationTelemetry>> ArrangeContractDialogAsync(
        FormContract contract,
        Func<QueuedSpeechInputClient, Task> enqueueUtterances)
        => ArrangeDialogAsync(
            new QueuedSpeechInputClient(),
            () => (new FixedFormsCatalogDataClient(CreateCatalogForContract(contract)),
                new MapMdaFormContractDataClient([contract])),
            enqueueUtterances,
            CreateRecordingTelemetry);

    internal static Task<DialogArrangement<QueuedSpeechInputClient, IEvaluationTelemetry>> ArrangeShortFormDialogAsync(
        IEvaluationTelemetry telemetry,
        params string[] transcripts)
        => ArrangeDialogAsync(
            new QueuedSpeechInputClient(),
            () => (new FixedFormsCatalogDataClient(CreateFormsCatalog()),
                new FixedMdaFormContractDataClient(CreateShortFormContract())),
            client => EnqueueUtterancesAsync(client, transcripts),
            _ => telemetry);

    internal static RecordingEvaluationTelemetry CreateRecordingTelemetry(
        StructuredCapturingLogger<EvaluationTelemetry> logger)
        => new(CreateTelemetry(logger));

    private static async Task<DialogArrangement<TSpeechClient, TTelemetry>> ArrangeDialogAsync<TSpeechClient, TTelemetry>(
        TSpeechClient speechClient,
        Func<(IFormsCatalogDataClient Catalog, IMdaFormContractDataClient Contracts)> createDataClients,
        Func<TSpeechClient, Task> enqueueUtterances,
        Func<StructuredCapturingLogger<EvaluationTelemetry>, TTelemetry> createTelemetry,
        ISpeechInteractionSignals? signals = null)
        where TSpeechClient : ISpeechInputClient
        where TTelemetry : IEvaluationTelemetry
    {
        signals ??= new SynchronousClientMessageBus().Signals;
        var tts = new RecordingTextToSpeechPlayer();
        var (catalog, contracts) = createDataClients();
        var telemetryLogger = new StructuredCapturingLogger<EvaluationTelemetry>();
        var telemetry = createTelemetry(telemetryLogger);

        await enqueueUtterances(speechClient);

        var dialog = CreateDialog(signals, speechClient, tts, catalog, contracts, telemetry);
        return new DialogArrangement<TSpeechClient, TTelemetry>(dialog, speechClient, tts, telemetry, telemetryLogger);
    }
}

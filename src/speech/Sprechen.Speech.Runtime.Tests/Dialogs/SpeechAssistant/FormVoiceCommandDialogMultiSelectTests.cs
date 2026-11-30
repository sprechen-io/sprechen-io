using System.Collections.Immutable;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogCatalogFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogSessionFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogTelemetryFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandMultiSelectContracts;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandDialogTestCollection))]
public sealed class FormVoiceCommandDialogMultiSelectTests
{
    [Fact]
    public async Task ExecuteAsync_WhenMultiSelectFirstTurnNamesOptionsAndDoneInOneBreath_SelectsBothAndCompletesWithoutASecondConfirmation()
    {
        // Zwei Optionen und fertig in einer Äußerung müssen direkt zur kanonischen Auswahl führen. fertig bestätigt die Auswahl bereits; eine zusätzliche generische Wertbestätigung entfällt.
        var contract = CreateMultiSelectContract("channels-form", "contactChannels", "Kontaktkanäle", minSelected: 1);

        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var mdaCatalog = new FixedFormsCatalogDataClient(CreateCatalogForContract(contract));
        var mdaFormContracts = new MapMdaFormContractDataClient([contract]);
        var telemetry = new RecordingEvaluationTelemetry(CreateTelemetry(
            new StructuredCapturingLogger<EvaluationTelemetry>()));

        await EnqueueUtterancesAsync(speechClient, 5);
        speechClient.Queue.EnqueueTranscript("E-mail, sms, fertig.", 86);
        speechClient.Queue.EnqueueTranscript("absenden");

        var dialog = CreateDialog(messageBus.Signals, speechClient, tts, mdaCatalog, mdaFormContracts, telemetry);

        var result = await RunDialogWithTimeoutAsync(dialog, contract, speechClient, tts);

        Assert.True(result.WasSubmitted);
        Assert.Equal("email|sms", result.ValuesByVariableId["contactChannels"]);

        Assert.DoesNotContain(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackConstraintViolation)
                && call.StringArguments.Contains("unrecognized_input"));

        // Weder die zusätzliche Frage Übernehmen oder ändern noch die rohe Auswahlform mit | darf in TTS-Anfragen erscheinen.
        Assert.DoesNotContain(tts.Calls, call => call.Text.Contains("Übernehmen oder ändern", StringComparison.Ordinal));
        Assert.DoesNotContain(tts.Calls, call => call.Text.Contains("email|sms", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ExecuteAsync_WhenOptionalMultiSelectCompletedEmpty_SpeaksKeineAndCommitsWithoutAbort()
    {
        // Eine leere optionale Auswahl muss übernommen werden und das Formular absendbar bleiben. Die angeforderte Rückmeldung nennt dafür das lokalisierte Wort keine.
        var contract = CreateMultiSelectContract("topics-form", "newsletterTopics", "Interessen", minSelected: 0);

        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var mdaCatalog = new FixedFormsCatalogDataClient(CreateCatalogForContract(contract));
        var mdaFormContracts = new MapMdaFormContractDataClient([contract]);
        var telemetry = new RecordingEvaluationTelemetry(CreateTelemetry(
            new StructuredCapturingLogger<EvaluationTelemetry>()));

        await EnqueueUtterancesAsync(speechClient, 5);
        speechClient.Queue.EnqueueTranscript("Fertig", 97);
        speechClient.Queue.EnqueueTranscript("ja", 90);
        speechClient.Queue.EnqueueTranscript("absenden");

        var dialog = CreateDialog(messageBus.Signals, speechClient, tts, mdaCatalog, mdaFormContracts, telemetry);

        var result = await RunDialogWithTimeoutAsync(dialog, contract, speechClient, tts);

        Assert.True(result.WasSubmitted);
        Assert.Equal(string.Empty, result.ValuesByVariableId["newsletterTopics"]);

        Assert.Contains(tts.Calls, call => call.Text.Contains("keine", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task ExecuteAsync_WhenMandatoryMultiSelectDoneOnEmpty_RefusesAndCompletesOnlyAfterASelection()
    {
        // Bei minSelected 1 darf fertig ohne Auswahl nicht genügen; erst nach einer tatsächlich genannten Option kann das Feld enden.
        var contract = CreateMultiSelectContract("channels-form", "contactChannels", "Kontaktkanäle", minSelected: 1);

        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var mdaCatalog = new FixedFormsCatalogDataClient(CreateCatalogForContract(contract));
        var mdaFormContracts = new MapMdaFormContractDataClient([contract]);
        var telemetry = new RecordingEvaluationTelemetry(CreateTelemetry(
            new StructuredCapturingLogger<EvaluationTelemetry>()));

        await EnqueueUtterancesAsync(speechClient, 7);
        speechClient.Queue.EnqueueTranscript("Fertig", 96);
        speechClient.Queue.EnqueueTranscript("E-Mail", 88);
        speechClient.Queue.EnqueueTranscript("fertig", 95);
        speechClient.Queue.EnqueueTranscript("absenden");
        speechClient.Queue.EnqueueTranscript("ja", 90);
        speechClient.Queue.EnqueueTranscript("absenden");

        var dialog = CreateDialog(messageBus.Signals, speechClient, tts, mdaCatalog, mdaFormContracts, telemetry);

        var result = await RunDialogWithTimeoutAsync(dialog, contract, speechClient, tts);

        Assert.True(result.WasSubmitted);
        Assert.Equal("email", result.ValuesByVariableId["contactChannels"]);
        Assert.Contains(tts.Calls, call => call.Text.Contains("Noch nichts gewählt", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ExecuteAsync_WhenMultiSelectNamesOptionsThenAccepts_SelectionConfirmNamesBothAndUebernehmenCommitsOnce()
    {
        // Ohne Abschlusswort fragt die gemeinsame Auswahlbestätigung nach und nennt beide Optionen. Einmal übernehmen genügt; Absenden bleibt eine eigene Aktion.
        var contract = CreateMultiSelectContract("channels-form", "contactChannels", "Kontaktkanäle", minSelected: 1);

        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var mdaCatalog = new FixedFormsCatalogDataClient(CreateCatalogForContract(contract));
        var mdaFormContracts = new MapMdaFormContractDataClient([contract]);
        var telemetry = new RecordingEvaluationTelemetry(CreateTelemetry(
            new StructuredCapturingLogger<EvaluationTelemetry>()));

        await EnqueueUtterancesAsync(speechClient, 8);
        speechClient.Queue.EnqueueTranscript("E-Mail, SMS", 90);
        speechClient.Queue.EnqueueTranscript("übernehmen", 95);
        speechClient.Queue.EnqueueTranscript("absenden");

        var dialog = CreateDialog(messageBus.Signals, speechClient, tts, mdaCatalog, mdaFormContracts, telemetry);

        var result = await RunDialogWithTimeoutAsync(dialog, contract, speechClient, tts);

        Assert.True(result.WasSubmitted);
        Assert.Equal("email|sms", result.ValuesByVariableId["contactChannels"]);

        Assert.Contains(tts.Calls, call => call.Text.Contains("E-Mail, SMS", StringComparison.Ordinal)
            && call.Text.Contains("Übernehmen", StringComparison.Ordinal));
        Assert.DoesNotContain(tts.Calls, call => call.Text.Contains("Übernehmen oder ändern", StringComparison.Ordinal));
        Assert.DoesNotContain(tts.Calls, call => call.Text.Contains("email|sms", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ExecuteAsync_WhenMultiSelectExtendedAtConfirmTurn_ReConfirmsBothThenAcceptCommits()
    {
        // Eine weitere Option an der Bestätigungsfrage erweitert die Menge und muss in der erneuten Bestätigung zusammen mit der bisherigen Auswahl erscheinen.
        var contract = CreateMultiSelectContract("channels-form", "contactChannels", "Kontaktkanäle", minSelected: 1);

        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var mdaCatalog = new FixedFormsCatalogDataClient(CreateCatalogForContract(contract));
        var mdaFormContracts = new MapMdaFormContractDataClient([contract]);
        var telemetry = new RecordingEvaluationTelemetry(CreateTelemetry(
            new StructuredCapturingLogger<EvaluationTelemetry>()));

        await EnqueueUtterancesAsync(speechClient, 8);
        speechClient.Queue.EnqueueTranscript("E-Mail", 88);
        speechClient.Queue.EnqueueTranscript("SMS", 90);
        speechClient.Queue.EnqueueTranscript("übernehmen", 95);
        speechClient.Queue.EnqueueTranscript("absenden");

        var dialog = CreateDialog(messageBus.Signals, speechClient, tts, mdaCatalog, mdaFormContracts, telemetry);

        var result = await RunDialogWithTimeoutAsync(dialog, contract, speechClient, tts);

        Assert.True(result.WasSubmitted);
        Assert.Equal("email|sms", result.ValuesByVariableId["contactChannels"]);
        Assert.Contains(tts.Calls, call => call.Text.Contains("E-Mail, SMS", StringComparison.Ordinal));
        Assert.DoesNotContain(tts.Calls, call => call.Text.Contains("Übernehmen oder ändern", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ExecuteAsync_WhenMultiSelectFinalizedWithDoneSynonym_StillCommitsAndSkipsTheGenericConfirmation()
    {
        // fertig bestätigt die Auswahl auch in einer eigenen späteren Äußerung. Danach ist keine generische Bestätigung nötig; absenden beendet das Formular.
        var contract = CreateMultiSelectContract("channels-form", "contactChannels", "Kontaktkanäle", minSelected: 1);

        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var mdaCatalog = new FixedFormsCatalogDataClient(CreateCatalogForContract(contract));
        var mdaFormContracts = new MapMdaFormContractDataClient([contract]);
        var telemetry = new RecordingEvaluationTelemetry(CreateTelemetry(
            new StructuredCapturingLogger<EvaluationTelemetry>()));

        await EnqueueUtterancesAsync(speechClient, 8);
        speechClient.Queue.EnqueueTranscript("E-Mail", 88);
        speechClient.Queue.EnqueueTranscript("fertig", 95);
        speechClient.Queue.EnqueueTranscript("absenden");

        var dialog = CreateDialog(messageBus.Signals, speechClient, tts, mdaCatalog, mdaFormContracts, telemetry);

        var result = await RunDialogWithTimeoutAsync(dialog, contract, speechClient, tts);

        Assert.True(result.WasSubmitted);
        Assert.Equal("email", result.ValuesByVariableId["contactChannels"]);
        Assert.DoesNotContain(tts.Calls, call => call.Text.Contains("Übernehmen oder ändern", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ExecuteAsync_WhenMultiSelectFinalizedInlineAndAnotherFieldFollows_CommitAcknowledgmentNamesTheCommittedItems()
    {
        // Wenn nach der Auswahl ein weiteres Feld folgt, muss die Übernahmerückmeldung beide tatsächlich übernommenen Optionen benennen.
        var contract = CreateTwoMultiSelectContract("channels-form", "contactChannels", "Kontaktkanäle", "secondChannels", "Zweitkanäle");

        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var mdaCatalog = new FixedFormsCatalogDataClient(CreateCatalogForContract(contract));
        var mdaFormContracts = new MapMdaFormContractDataClient([contract]);
        var telemetry = new RecordingEvaluationTelemetry(CreateTelemetry(
            new StructuredCapturingLogger<EvaluationTelemetry>()));

        await EnqueueUtterancesAsync(speechClient, 10);
        speechClient.Queue.EnqueueTranscript("E-mail, sms, fertig.", 86);
        speechClient.Queue.EnqueueTranscript("E-Mail, fertig.", 90);
        speechClient.Queue.EnqueueTranscript("absenden");

        var dialog = CreateDialog(messageBus.Signals, speechClient, tts, mdaCatalog, mdaFormContracts, telemetry);

        var result = await RunDialogWithTimeoutAsync(dialog, contract, speechClient, tts);

        Assert.True(result.WasSubmitted);
        Assert.Equal("email|sms", result.ValuesByVariableId["contactChannels"]);

        Assert.Contains(
            tts.Calls,
            call => call.Text.Contains("E-Mail, SMS", StringComparison.Ordinal)
                && call.Text.Contains("wurde übernommen", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ExecuteAsync_WhenMultiSelectFinalizedPausedAndAnotherFieldFollows_CommitAcknowledgmentNamesTheCommittedItem()
    {
        // Auch ein getrennt gesprochenes fertig muss eine Rückmeldung mit dem übernommenen Wert erzeugen. wurde übernommen unterscheidet sie von der vorherigen Einladung Übernehmen.
        var contract = CreateTwoMultiSelectContract("channels-form", "contactChannels", "Kontaktkanäle", "secondChannels", "Zweitkanäle");

        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var mdaCatalog = new FixedFormsCatalogDataClient(CreateCatalogForContract(contract));
        var mdaFormContracts = new MapMdaFormContractDataClient([contract]);
        var telemetry = new RecordingEvaluationTelemetry(CreateTelemetry(
            new StructuredCapturingLogger<EvaluationTelemetry>()));

        await EnqueueUtterancesAsync(speechClient, 10);
        speechClient.Queue.EnqueueTranscript("E-Mail", 88);
        speechClient.Queue.EnqueueTranscript("fertig", 95);
        speechClient.Queue.EnqueueTranscript("E-Mail, fertig.", 90);
        speechClient.Queue.EnqueueTranscript("absenden");

        var dialog = CreateDialog(messageBus.Signals, speechClient, tts, mdaCatalog, mdaFormContracts, telemetry);

        var result = await RunDialogWithTimeoutAsync(dialog, contract, speechClient, tts);

        Assert.True(result.WasSubmitted);
        Assert.Equal("email", result.ValuesByVariableId["contactChannels"]);

        Assert.Contains(
            tts.Calls,
            call => call.Text.Contains("wurde übernommen", StringComparison.Ordinal)
                && call.Text.Contains("E-Mail", StringComparison.Ordinal));
    }

    private static async Task<VoiceCommandDialogResult> RunDialogWithTimeoutAsync(
        FormVoiceCommandDialog dialog,
        FormContract contract,
        QueuedSpeechInputClient speechClient,
        RecordingTextToSpeechPlayer tts)
    {
        var executionTask = dialog.ExecuteAsync(
            "de",
            contract.ApplicationId,
            formId: contract.FormId,
            SpeechAssistantApplicationSessionState.Empty,
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
            CancellationToken.None);

        var completedTask = await Task.WhenAny(executionTask, Task.Delay(DialogExecutionTimeout));
        if (!ReferenceEquals(executionTask, completedTask))
        {
            var prompts = string.Join(" || ", tts.Calls.Select(call => call.Text));
            throw new Xunit.Sdk.XunitException(
                $"Multi-select dialog timed out. RecordCallCount={speechClient.RecordCallCount}, Prompts={prompts}");
        }

        return await executionTask;
    }
}

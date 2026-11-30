using Sprechen.Speech.ModelRuntime.PromptTemplates;
using Sprechen.Proto;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using System.Collections.Immutable;
using System.Text.Json;
using Sprechen.Contracts.FormSurfaces;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormSurfaces;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Telemetry;
using Sprechen.Speech.App.Contracts.Services;
using Sprechen.Speech.Runtime.Tests.Integration;
using Sprechen.Speech.Runtime.Tests.TestDoubles;
using Sprechen.Speech.Runtime.Tests.Testing;
using ReferenceFormDefinitionBuilder = Sprechen.Contracts.FormSurfaces.FormSurfaceDefinitionBuilder;
using SpeechSupportedLanguage = Sprechen.Speech.LanguageContracts.SupportedLanguage;
using Sprechen.Mda.Contracts.V1.Identifiers;

using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogSessionFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogTelemetryFixture;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

// Die Mehrfachauswahltests und die Tests zur Sprachausgabereihenfolge verwenden denselben Dialogaufbau.
[Collection(nameof(FormVoiceCommandDialogTestCollection))]
public sealed class FormVoiceCommandDialogTests
{
    private const int DiscoveryDemoSetupRecordingCount = 10;

    [Fact]
    public async Task ExecuteAsync_WhenApplicationProvided_PromptsAndConfirmsEachField_AndEmitsEvaluationTelemetry()
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();

        var mdaCatalog = new FixedFormsCatalogDataClient(CreateFormsCatalog());
        var mdaFormContracts = new FixedMdaFormContractDataClient(CreateShortFormContract());
        var evaluationSession = new EvaluationSession("test-session", EvaluationChannel.Voice, "short-form", "form-1");
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Strict);
        telemetry
            .Setup(t => t.StartSessionAsync("short-form", "short-form", "de", EvaluationChannel.Voice, It.IsAny<CancellationToken>()))
            .ReturnsAsync(evaluationSession);
        ConfigureSubmittedSessionTelemetry(telemetry, evaluationSession);
        ConfigureFieldAndCommandTelemetry(telemetry, evaluationSession);
        telemetry
            .Setup(t => t.TrackAmbiguityResolved(
                evaluationSession,
                It.IsAny<string>(),
                It.IsAny<string>(),
                CommandSignalClass.NoCommand,
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string?>()));

        await EnqueueUtterancesAsync(speechClient, 9);
        speechClient.EnqueueTranscript("Max");
        speechClient.EnqueueTranscript("übernehmen");
        speechClient.EnqueueTranscript("Mustermann");
        speechClient.EnqueueTranscript("übernehmen");
        speechClient.EnqueueTranscript("max@example.com");
        speechClient.EnqueueTranscript("übernehmen");
        speechClient.EnqueueTranscript("max@example.com");
        speechClient.EnqueueTranscript("übernehmen");
        speechClient.EnqueueTranscript("absenden");

        var dialog = CreateDialog(
            messageBus,
            speechClient,
            tts,
            mdaCatalog,
            mdaFormContracts,
            telemetry.Object);

        var result = await dialog.ExecuteAsync(
            "de",
            "short-form",
            formId: null,
            SpeechAssistantApplicationSessionState.Empty,
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
            CancellationToken.None);

        Assert.Equal(9, speechClient.RecordCallCount);
        Assert.Equal(9, speechClient.SpeechToTextCallCount);
        Assert.True(result.WasSubmitted);

        var calls = tts.Calls.ToArray();
        Assert.Equal(15, calls.Length);

        Assert.Equal("Formular Kurzformular. Es gibt 1 relevante Feldgruppen. Nun die Liste, Nummer 1 ist Kontakt.. Eingabefelder abgeschlossen 0 von 4. Für Hilfe sagen Sie Okay Alex Hilfe. Für alle Befehle sagen Sie: Okay Alex welche Befehle.", calls[0].Text);

        Assert.Equal("Feldgruppe Kontakt.", calls[1].Text);

        Assert.Equal("Feld 1 von 4 heißt Vorname. Oder sagen Sie buchstabieren.", calls[2].Text);
        Assert.Equal("Vorname ist Max. Zum Übernehmen sagen Sie übernehmen. Zum Korrigieren sagen Sie ändern oder buchstabieren.", calls[3].Text);
        Assert.Equal("Der Wert wurde übernommen.", calls[4].Text);

        Assert.Equal("Feld 2 von 4 heißt Nachname.", calls[5].Text);
        Assert.Equal("Nachname ist Mustermann. Zum Übernehmen sagen Sie übernehmen. Zum Korrigieren sagen Sie ändern oder buchstabieren.", calls[6].Text);
        Assert.Equal("Der Wert wurde übernommen.", calls[7].Text);

        // Nach zwei ausführlichen Wertbestätigungen folgt an Feld 3 und 4 nur die kurze Erinnerung.
        Assert.Equal("Feld 3 von 4 heißt E-Mail.", calls[8].Text);
        Assert.Equal("E-Mail ist max@example.com. Übernehmen oder ändern?", calls[9].Text);
        Assert.Equal("Der Wert wurde übernommen.", calls[10].Text);

        Assert.Equal("Feld 4 von 4 heißt E-Mail wiederholen.", calls[11].Text);
        Assert.Equal("E-Mail wiederholen ist max@example.com. Übernehmen oder ändern?", calls[12].Text);

        // Nach dem letzten Feld bleibt die Abschlussprüfung offen, bis ausdrücklich abgesendet wird.
        Assert.Equal(FormDialogFlowPromptTextResolver.GetFormClosingReviewPrompt("de", PolitenessLevel.Formal), calls[13].Text);
        Assert.Equal("Das Formular wurde abgesendet.", calls[14].Text);

        telemetry.Verify(t => t.EndSessionAsync(evaluationSession, EvaluationOutcome.Submitted, It.IsAny<EvaluationTaskCompletion>(), It.IsAny<CancellationToken>()), Times.Once);
        telemetry.Verify(t => t.TrackFieldFocus(evaluationSession, It.IsAny<string>()), Times.Exactly(4));
        telemetry.Verify(t => t.TrackFieldAttempt(evaluationSession, It.IsAny<string>(), "voice", true, It.IsAny<int?>()), Times.Exactly(4));
        telemetry.Verify(t => t.TrackConstraintViolation(
            evaluationSession,
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>()), Times.Never);
        telemetry.Verify(t => t.TrackGlobalCommand(evaluationSession, "submit"), Times.Once);
        telemetry.Verify(t => t.TrackStateEntry(evaluationSession, "PROMPTING"), Times.Exactly(5));
        telemetry.Verify(t => t.TrackStateEntry(evaluationSession, "LISTENING"), Times.Exactly(5));
        telemetry.Verify(t => t.TrackStateEntry(evaluationSession, "CONFIRMATION"), Times.Exactly(4));
    }

    // Auch nach unsicherer Buchstabierung muss verankerte Hilfe den Einstieg wieder ermöglichen, ohne eine falsche Nichtverstehensmeldung.
    [Fact]
    public async Task ExecuteAsync_WhenAnchoredHelpAnswersTheSpellingEscalation_HelpSoundsAndTheFieldCompletes()
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var mdaCatalog = new FixedFormsCatalogDataClient(CreateOneFieldDefinitions());
        var mdaFormContracts = new FixedMdaFormContractDataClient(CreateInputModeContract(InputModes.Voice, InputModes.Keyboard));
        var telemetryLogger = new StructuredCapturingLogger<EvaluationTelemetry>();
        var telemetry = new RecordingEvaluationTelemetry(CreateTelemetry(
            telemetryLogger));

        await EnqueueUtterancesAsync(speechClient, 8);
        speechClient.EnqueueTranscript("befehl buchstabieren an");
        speechClient.EnqueueTranscript("a wie anton", 40);
        speechClient.EnqueueTranscript("fertig");
        speechClient.EnqueueTranscript("befehl hilfe");
        speechClient.EnqueueTranscript("b wie berta", 90);
        speechClient.EnqueueTranscript("fertig");
        speechClient.EnqueueTranscript("übernehmen");
        speechClient.EnqueueTranscript("absenden");

        var dialog = CreateDialog(messageBus, speechClient, tts, mdaCatalog, mdaFormContracts, telemetry);

        var result = await dialog.ExecuteAsync(
            "de",
            "one-field",
            formId: null,
            SpeechAssistantApplicationSessionState.Empty,
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
            CancellationToken.None);

        var spoken = tts.Calls.Select(call => call.Text).ToList();
        var joined = string.Join(" || ", spoken);
        Assert.True(result.WasSubmitted, $"Prompts={joined}");
        Assert.Equal("b", result.ValuesByVariableId["name"]);

        Assert.Equal(
            1,
            spoken.Count(text => text.Contains("möglicherweise falsch verstanden", StringComparison.Ordinal)));
        var escalationIndex = spoken.FindIndex(text => text.Contains("möglicherweise falsch verstanden", StringComparison.Ordinal));
        var helpIndex = spoken.FindIndex(escalationIndex + 1, text => text.Contains("welche Befehle", StringComparison.Ordinal));
        Assert.True(helpIndex > escalationIndex, $"help must follow the escalation readback. Prompts={joined}");
        Assert.DoesNotContain(spoken, text => text.Contains("nicht verstanden", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ExecuteAsync_WhenCancelledDuringFirstField_DoesNotConfirmValue_AndEmitsCancelledTelemetry()
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();

        var mdaCatalog = new FixedFormsCatalogDataClient(CreateFormsCatalog());
        var mdaFormContracts = new FixedMdaFormContractDataClient(CreateShortFormContract());
        var evaluationSession = new EvaluationSession("cancel-session", EvaluationChannel.Voice, "short-form", "form-1");
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Strict);
        telemetry
            .Setup(t => t.StartSessionAsync("short-form", "short-form", "de", EvaluationChannel.Voice, It.IsAny<CancellationToken>()))
            .ReturnsAsync(evaluationSession);
        telemetry
            .Setup(t => t.EndSessionAsync(evaluationSession, It.IsAny<EvaluationOutcome>(), It.IsAny<EvaluationTaskCompletion>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateAcceptance(evaluationSession));
        ConfigureAcceptedTerminalCommit(telemetry, evaluationSession);
        ConfigureFieldAndCommandTelemetry(telemetry, evaluationSession);
        telemetry
            .Setup(t => t.TrackDestructiveCommandResolved(
                evaluationSession,
                GlobalCommandIds.Cancel,
                true,
                false));
        telemetry
            .Setup(t => t.TrackAmbiguityResolved(
                evaluationSession,
                It.IsAny<string>(),
                It.IsAny<string>(),
                CommandSignalClass.Clear,
                It.IsAny<string>(),
                It.IsAny<string>(),
                GlobalCommandIds.Cancel));

        await EnqueueUtterancesAsync(speechClient, 2);
        // Im Textfeld benötigt Abbrechen den ausdrücklich gesetzten Befehlsanker.
        speechClient.EnqueueTranscript("befehl abbrechen");
        speechClient.EnqueueTranscript("ja");

        var dialog = CreateDialog(
            messageBus,
            speechClient,
            tts,
            mdaCatalog,
            mdaFormContracts,
            telemetry.Object);

        var result = await dialog.ExecuteAsync(
            "de",
            "short-form",
            formId: null,
            SpeechAssistantApplicationSessionState.Empty,
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
            CancellationToken.None);

        var calls = tts.Calls.ToArray();
        Assert.StartsWith("Formular ", calls[0].Text);
        calls = calls.Skip(1).ToArray();
        Assert.Equal(4, calls.Length);
        Assert.Equal("Feldgruppe Kontakt.", calls[0].Text);
        Assert.Equal("Feld 1 von 4 heißt Vorname. Oder sagen Sie buchstabieren.", calls[1].Text);
        Assert.Equal("M\u00f6chten Sie wirklich abbrechen? Bitte sagen Sie ja oder nein.", calls[2].Text);
        Assert.Equal("Die Aufgabe wurde abgebrochen.", calls[3].Text);
        Assert.True(result.WasCancelled);

        telemetry.Verify(t => t.TrackGlobalCommand(evaluationSession, "cancel"), Times.Once);
        telemetry.Verify(t => t.TrackDestructiveCommandResolved(
            evaluationSession,
            GlobalCommandIds.Cancel,
            true,
            false), Times.Once);
        telemetry.Verify(t => t.EndSessionAsync(evaluationSession, EvaluationOutcome.Aborted, It.IsAny<EvaluationTaskCompletion>(), It.IsAny<CancellationToken>()), Times.Once);
        telemetry.Verify(t => t.TrackFieldAttempt(evaluationSession, It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<int?>()), Times.Never);
        telemetry.Verify(t => t.TrackStateEntry(evaluationSession, "PROMPTING"), Times.Once);
        telemetry.Verify(t => t.TrackStateEntry(evaluationSession, "LISTENING"), Times.Once);
        telemetry.Verify(t => t.TrackStateEntry(evaluationSession, "CONFIRMATION"), Times.Never);
    }

    [Fact]
    public async Task ExecuteAsync_WhenSharedVariablesConfigured_CarriesValuesFromPrerequisiteForm_AndAnnounces()
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();

        var catalog = CreateSharedVariablesCatalog();
        var mdaCatalog = new FixedFormsCatalogDataClient(catalog);
        var mdaFormContracts = new MapMdaFormContractDataClient([CreateSharedVariablesTargetContract()]);
        var applicationSession = new SpeechAssistantApplicationSessionState(
            ImmutableDictionary.Create<string, SpeechAssistantFormSessionState>(StringComparer.OrdinalIgnoreCase)
                .Add(
                    "part1",
                    new SpeechAssistantFormSessionState(
                        ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase).Add("email", "max@example.com"),
                        IsSubmitted: true)));

        var evaluationSession = new EvaluationSession("shared-session", EvaluationChannel.Voice, "sample.multi", "form-1");
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Strict);
        telemetry
            .Setup(t => t.StartSessionAsync("sample.multi", "part2", "de", EvaluationChannel.Voice, It.IsAny<CancellationToken>()))
            .ReturnsAsync(evaluationSession);
        ConfigureSubmittedSessionTelemetry(telemetry, evaluationSession);
        ConfigureFieldAndCommandTelemetry(telemetry, evaluationSession);
        ConfigureRepairTelemetry(telemetry, evaluationSession);
        telemetry
            .Setup(t => t.TrackAmbiguityResolved(
                evaluationSession,
                It.IsAny<string>(),
                It.IsAny<string>(),
                CommandSignalClass.Clear,
                It.IsAny<string>(),
                It.IsAny<string>(),
                GlobalCommandIds.Next));

        await EnqueueUtterancesAsync(speechClient, 2);
        speechClient.EnqueueTranscript("befehl weiter");
        speechClient.EnqueueTranscript("absenden");

        var dialog = CreateDialog(
            messageBus,
            speechClient,
            tts,
            mdaCatalog,
            mdaFormContracts,
            telemetry.Object);

        var result = await dialog.ExecuteAsync(
            "de",
            "sample.multi",
            formId: "part2",
            applicationSession,
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
            CancellationToken.None);

        Assert.True(result.WasSubmitted);
        Assert.Equal("max@example.com", result.ValuesByVariableId["email"]);

        var calls = tts.Calls.ToArray();
        Assert.StartsWith("Formular ", calls[1].Text);
        calls = calls.Where((call, index) => index != 1).ToArray();
        Assert.Equal(4, calls.Length);
        Assert.Equal("Ein Hinweis vorab. Ich habe E-Mail aus dem Formular Teil 1 \u00fcbernommen.", calls[0].Text);
        Assert.Equal("Feldgruppe Main.", calls[1].Text);
        Assert.Equal("Feld 1 von 1 heißt E-Mail. Oder sagen Sie buchstabieren.", calls[2].Text);
        Assert.Equal("Das Formular wurde abgesendet.", calls[3].Text);

        telemetry.Verify(t => t.EndSessionAsync(evaluationSession, EvaluationOutcome.Submitted, It.IsAny<EvaluationTaskCompletion>(), It.IsAny<CancellationToken>()), Times.Once);
        telemetry.Verify(t => t.TrackGlobalCommand(evaluationSession, "next"), Times.Once);
    }

    [Fact]
    public async Task ExecuteAsync_WhenUsingConcreteTelemetry_EmitsTaskEndWithoutAJudgeableTarget()
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var mdaCatalog = new FixedFormsCatalogDataClient(CreateOneFieldDefinitions());
        var mdaFormContracts = new FixedMdaFormContractDataClient(CreateOneFieldContract());
        var telemetryLogger = new StructuredCapturingLogger<EvaluationTelemetry>();
        var telemetry = CreateTelemetry(
            telemetryLogger);

        await EnqueueUtterancesAsync(speechClient, 3);
        speechClient.EnqueueTranscript("Max");
        speechClient.EnqueueTranscript("übernehmen");
        speechClient.EnqueueTranscript("absenden");

        var dialog = CreateDialog(
            messageBus,
            speechClient,
            tts,
            mdaCatalog,
            mdaFormContracts,
            telemetry);

        var result = await dialog.ExecuteAsync(
            "de",
            "one-field",
            formId: null,
            SpeechAssistantApplicationSessionState.Empty,
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
            CancellationToken.None);

        Assert.True(result.WasSubmitted);

        var taskStartEntry = Assert.Single(
            telemetryLogger.Entries,
            entry => string.Equals(entry.Values["event"] as string, "task_start", StringComparison.Ordinal));

        var taskEndEntry = Assert.Single(
            telemetryLogger.Entries,
            entry => string.Equals(entry.Values["event"] as string, "task_end", StringComparison.Ordinal));

        Assert.Equal("one-field", taskStartEntry.Values["task_id"]);
        Assert.Equal("one-field", taskEndEntry.Values["task_id"]);
        Assert.All(telemetryLogger.Entries, entry =>
        {
            Assert.Equal("one-field", entry.Values["task_id"]);
            Assert.Equal("one-field", entry.Values["application_id"]);
        });

        var taskEndData = Assert.IsType<string>(taskEndEntry.Values["data"]);
        using var taskEndJson = JsonDocument.Parse(taskEndData);
        // Dieses Kanalereignis belegt das Absenden, nicht das Erreichen des Aufgabenziels.
        // Ohne zweigliedrige Aufgabenkarte bleibt der Abweichungscode none.
        Assert.Equal("process_submitted", taskEndJson.RootElement.GetProperty("end_state").GetString());
        Assert.Equal(TelemetryMismatchCodes.None, taskEndJson.RootElement.GetProperty("mismatch_code").GetString());
        Assert.Equal(TelemetryCorrectnessBases.LogAndSystemCheck, taskEndJson.RootElement.GetProperty("correctness_basis").GetString());
        Assert.Equal(4, taskEndJson.RootElement.EnumerateObject().Count());

        Assert.DoesNotContain(
            telemetryLogger.Entries,
            entry => string.Equals(entry.Values["event"] as string, "manual_step", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ExecuteAsync_AtClosingTurn_ReviewsAllValuesThenSubmitsOnlyOnExplicitSubmit()
    {
        // Die Abschlussprüfung bleibt nach einer Zusammenfassung erneut offen; erst das ausdrückliche Absenden beendet sie.
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var mdaCatalog = new FixedFormsCatalogDataClient(CreateOneFieldDefinitions());
        var mdaFormContracts = new FixedMdaFormContractDataClient(CreateRequiredOneFieldContract());
        var telemetryLogger = new StructuredCapturingLogger<EvaluationTelemetry>();
        var telemetry = CreateTelemetry(
            telemetryLogger);

        await EnqueueUtterancesAsync(speechClient, 4);
        speechClient.EnqueueTranscript("Max");
        speechClient.EnqueueTranscript("übernehmen");
        speechClient.EnqueueTranscript("zusammenfassung");
        speechClient.EnqueueTranscript("absenden");

        var dialog = CreateDialog(
            messageBus,
            speechClient,
            tts,
            mdaCatalog,
            mdaFormContracts,
            telemetry);

        var executionTask = dialog.ExecuteAsync(
            "de",
            "one-field",
            formId: null,
            SpeechAssistantApplicationSessionState.Empty,
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
            CancellationToken.None);
        var completedTask = await Task.WhenAny(executionTask, Task.Delay(DialogExecutionTimeout));
        if (!ReferenceEquals(executionTask, completedTask))
        {
            var prompts = string.Join(" || ", tts.Calls.Select(call => call.Text));
            throw new Xunit.Sdk.XunitException(
                $"Closing-turn review dialog timed out. RecordCallCount={speechClient.RecordCallCount}, SpeechToTextCallCount={speechClient.SpeechToTextCallCount}, Prompts={prompts}");
        }

        var result = await executionTask;

        Assert.True(result.WasSubmitted);
        Assert.Equal("Max", result.ValuesByVariableId["name"]);

        var closingPrompt = FormDialogFlowPromptTextResolver.GetFormClosingReviewPrompt("de", PolitenessLevel.Formal);
        Assert.True(
            tts.Calls.Count(call => string.Equals(call.Text, closingPrompt, StringComparison.Ordinal)) >= 2,
            $"Expected the closing offer to be re-spoken. Prompts={string.Join(" || ", tts.Calls.Select(call => call.Text))}");
        Assert.Contains(tts.Calls, call => call.Text.Contains("Name ist Max", StringComparison.Ordinal));
        Assert.Contains(tts.Calls, call => string.Equals(call.Text, "Das Formular wurde abgesendet.", StringComparison.Ordinal));
        Assert.Contains(telemetryLogger.Entries, entry =>
            string.Equals(entry.Values["event"] as string, "intent_recognized", StringComparison.Ordinal)
            && (entry.Values["data"] as string)?.Contains("\"submit\"", StringComparison.Ordinal) == true);
    }

    [Fact]
    public async Task ExecuteAsync_WhenCancelled_EmitsTaskEndWithoutAReachedTarget()
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var mdaCatalog = new FixedFormsCatalogDataClient(CreateOneFieldDefinitions());
        var mdaFormContracts = new FixedMdaFormContractDataClient(CreateOneFieldContract());
        var telemetryLogger = new StructuredCapturingLogger<EvaluationTelemetry>();
        var telemetry = CreateTelemetry(
            telemetryLogger);

        await EnqueueUtterancesAsync(speechClient, 2);
        // Der Abbruch während der Feldeingabe verwendet den ausdrücklichen Anker befehl.
        speechClient.EnqueueTranscript("befehl abbrechen");
        speechClient.EnqueueTranscript("ja");

        var dialog = CreateDialog(
            messageBus,
            speechClient,
            tts,
            mdaCatalog,
            mdaFormContracts,
            telemetry);

        var result = await dialog.ExecuteAsync(
            "de",
            "one-field",
            formId: null,
            SpeechAssistantApplicationSessionState.Empty,
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
            CancellationToken.None);

        Assert.True(result.WasCancelled);

        var taskEnd = GetTaskEndData(telemetryLogger.Entries);
        // not_submitted bezeichnet den Kanalabschluss, unabhängig vom späteren Aufgabenurteil.
        Assert.Equal("not_submitted", taskEnd.GetProperty("end_state").GetString());
    }

    [Fact]
    public async Task ExecuteAsync_WhenReturningToAppSelection_EmitsTaskEndWithoutAReachedTarget()
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var mdaCatalog = new FixedFormsCatalogDataClient(CreateSharedVariablesCatalog());
        var mdaFormContracts = new MapMdaFormContractDataClient([CreateSharedVariablesTargetContract()]);
        var telemetryLogger = new StructuredCapturingLogger<EvaluationTelemetry>();
        var telemetry = CreateTelemetry(
            telemetryLogger);

        await EnqueueUtterancesAsync(speechClient, 1);
        // Das Navigationskommando trägt den konfigurierten Anker Okay; ohne Anker wäre die Äußerung Feldinhalt.
        speechClient.EnqueueTranscript("Okay andere anwendung");

        var dialog = CreateDialog(
            messageBus,
            speechClient,
            tts,
            mdaCatalog,
            mdaFormContracts,
            telemetry);

        var result = await dialog.ExecuteAsync(
            "de",
            "sample.multi",
            formId: "part2",
            SpeechAssistantApplicationSessionState.Empty,
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
            CancellationToken.None);

        Assert.True(result.WasAbandoned);
        Assert.Equal(VoiceCommandNavigationKind.BackToAppSelection, result.Navigation);

        var taskEnd = GetTaskEndData(telemetryLogger.Entries);
        // Die Rückkehr zur Auswahl meldet not_submitted, ohne das fachliche Aufgabenurteil festzulegen.
        Assert.Equal("not_submitted", taskEnd.GetProperty("end_state").GetString());
    }

    [Fact]
    public async Task ExecuteAsync_WhenUsingDiscoveryAndEditCommands_CompletesDiscoveryNavigationAndCorrectionFlow()
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var contract = CreateDiscoveryDemoContract();
        var mdaCatalog = new FixedFormsCatalogDataClient(CreateCatalogForContract(contract));
        var mdaFormContracts = new MapMdaFormContractDataClient([contract]);
        var telemetryLogger = new StructuredCapturingLogger<EvaluationTelemetry>();
        var telemetry = CreateTelemetry(
            telemetryLogger);

        await EnqueueUtterancesAsync(speechClient, DiscoveryDemoSetupRecordingCount);
        await EnqueueUtterancesAsync(speechClient, 1);
        speechClient.EnqueueTranscript("Okay welche feldgruppen");
        speechClient.EnqueueTranscript("Okay gehe zu notizen");
        speechClient.EnqueueTranscript("Okay welche felder");
        speechClient.EnqueueTranscript("Okay gehe zu parkhinweis");
        speechClient.EnqueueTranscript("garage links");
        speechClient.EnqueueTranscript("Okay bearbeiten");
        speechClient.EnqueueTranscript("garage rechts");
        speechClient.EnqueueTranscript("übernehmen");
        speechClient.EnqueueTranscript("max@example.com");
        speechClient.EnqueueTranscript("übernehmen");
        speechClient.EnqueueTranscript("absenden");

        var dialog = CreateDialog(
            messageBus,
            speechClient,
            tts,
            mdaCatalog,
            mdaFormContracts,
            telemetry);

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
                $"Dialog execution timed out. RecordCallCount={speechClient.RecordCallCount}, SpeechToTextCallCount={speechClient.SpeechToTextCallCount}, PromptCallCount={tts.Calls.Count}. Prompts={prompts}");
        }

        var result = await executionTask;

        Assert.True(result.WasSubmitted);
        Assert.Equal("garage rechts", result.ValuesByVariableId["parkingNote"]);
        Assert.Equal("max@example.com", result.ValuesByVariableId["email"]);
        Assert.Contains(tts.Calls, call => call.Text.Contains("Es gibt 2 relevante Feldgruppen", StringComparison.Ordinal));
        Assert.Contains(tts.Calls, call => call.Text.Contains("Notizen", StringComparison.Ordinal) && call.Text.Contains("Kontakt", StringComparison.Ordinal));
        Assert.Contains(tts.Calls, call => call.Text.Contains("In der Feldgruppe Notizen", StringComparison.Ordinal) && call.Text.Contains("Parkhinweis", StringComparison.Ordinal));
        Assert.Contains(tts.Calls, call => call.Text.Contains("Bitte nennen Sie den korrigierten Wert.", StringComparison.Ordinal));
        Assert.Contains(tts.Calls, call => call.Text.Contains("Parkhinweis ist garage rechts", StringComparison.Ordinal));

        var taskEnd = GetTaskEndData(telemetryLogger.Entries);
        Assert.Equal("process_submitted", taskEnd.GetProperty("end_state").GetString());
    }

    internal static void ConfigureSubmittedSessionTelemetry(
        Mock<IEvaluationTelemetry> telemetry,
        EvaluationSession evaluationSession)
    {
        telemetry
            .Setup(t => t.EndSessionAsync(evaluationSession, EvaluationOutcome.Submitted, It.IsAny<EvaluationTaskCompletion>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateAcceptance(evaluationSession));
        ConfigureAcceptedTerminalCommit(telemetry, evaluationSession);
    }

    internal static void ConfigureFieldAndCommandTelemetry(
        Mock<IEvaluationTelemetry> telemetry,
        EvaluationSession evaluationSession)
    {
        telemetry
            .Setup(t => t.TrackFieldFocus(evaluationSession, It.IsAny<string>()));
        telemetry
            .Setup(t => t.TrackStatusSnapshot(evaluationSession, It.IsAny<EvaluationFormStatusSnapshot>()));
        telemetry
            .Setup(t => t.TrackFieldAndGroupStatus(evaluationSession, It.IsAny<EvaluationDetailedFormStatus>()));
        telemetry
            .Setup(t => t.TrackFieldAttempt(evaluationSession, It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<int?>()));
        telemetry
            .Setup(t => t.TrackConstraintViolation(evaluationSession, It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()));
        telemetry
            .Setup(t => t.TrackConstraintViolation(evaluationSession, It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<string>()));
        telemetry
            .Setup(t => t.TrackStateEntry(evaluationSession, It.IsAny<string>()));
        telemetry
            .Setup(t => t.TrackGlobalCommand(evaluationSession, It.IsAny<string>()));
    }

    internal static void ConfigureRepairTelemetry(
        Mock<IEvaluationTelemetry> telemetry,
        EvaluationSession evaluationSession)
    {
        telemetry
            .Setup(t => t.TrackRepairAttempt(evaluationSession, It.IsAny<string>(), It.IsAny<string>()));
        telemetry
            .Setup(t => t.TrackNoSpeechDetected(evaluationSession, It.IsAny<string>()));
        telemetry
            .Setup(t => t.TrackCommandRecognitionFailure(evaluationSession, It.IsAny<string>(), It.IsAny<string?>()));
    }

    private static EvaluationSessionAcceptance CreateAcceptance(EvaluationSession session)
        => new(
            session.SessionId,
            "0123456789abcdef0123456789abcdef",
            new string('a', 64));

    private static void ConfigureAcceptedTerminalCommit(
        Mock<IEvaluationTelemetry> telemetry,
        EvaluationSession session)
    {
        var acceptance = CreateAcceptance(session);
        telemetry
            .Setup(candidate => candidate.CommitSessionAsync(acceptance, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
    }

    internal static FormVoiceCommandDialog CreateDialog(
        ISpeechInteractionSignals messageBus,
        ISpeechInputClient speechClient,
        ITextToSpeechPlayer textToSpeechPlayer,
        IFormsCatalogDataClient mdaCatalog,
        IMdaFormContractDataClient mdaFormContracts,
        IEvaluationTelemetry telemetry,
        ISystemClock? cancelHandlerClock = null)
    {
        var transcriptParser = new FormTranscriptParser(new YesNoTranscriptClassifier(), new ModeledNegationParticleResolver());
        var recordingService = new FormVoiceCommandRecordingService(
            speechClient,
            speechClient as IModeAwareSpeechCaptureClient
                ?? throw new InvalidOperationException("FormVoiceCommandDialog tests require a mode-aware speech input double."));
        var speechService = FormVoiceCommandSpeechServiceTestFactory.Create(
            telemetry,
            messageBus,
            new SpeechRecognitionWorker(speechClient),
            textToSpeechPlayer,
            recordingService);
        var sharedVariableAnnouncementService = new FormVoiceCommandSharedVariableAnnouncementService(
            speechService,
            new SharedVariableAnnouncementContentResolver(
                new SharedVariableAnnouncementLabelResolver(),
                new SharedVariableAnnouncementSourceResolver()),
            new SharedVariableAnnouncementPromptResolver());
        var promptService = new FormVoiceCommandPromptService(speechService, sharedVariableAnnouncementService);
        var submissionService = new FormVoiceCommandSubmissionService(telemetry, speechService);
        var formMatcher = new FormVoiceCommandFormMatcher();
        var languageResolver = new LanguageChangeTargetResolver(CreateLanguageCatalog());
        var politenessResolver = new FormVoiceCommandPolitenessResolver();
        var handlers = new IFormVoiceCommandGlobalCommandHandler[]
        {
            new FormVoiceCommandNavigationHandler(telemetry, submissionService, speechService),
            new FormVoiceCommandHelpHandler(promptService),
            new FormVoiceCommandStatusHandler(telemetry, speechService),
            new FormVoiceCommandDiscoveryHandler(speechService),
            new FormVoiceCommandJumpHandler(telemetry, speechService),
            new FormVoiceCommandInputModeHandler(telemetry, speechService),
            new FormVoiceCommandErrorHandler(telemetry, speechService),
            new FormVoiceCommandSubmitHandler(submissionService),
            new FormVoiceCommandCancelHandler(
                cancelHandlerClock ?? new FixedClock(new DateTimeOffset(2026, 2, 8, 15, 0, 0, TimeSpan.Zero)),
                telemetry,
                speechService),
            new FormVoiceCommandFormStatusHandler(telemetry, speechService),
            new FormVoiceCommandChangeLanguageHandler(telemetry, languageResolver, speechService),
            new FormVoiceCommandChangePolitenessHandler(telemetry, politenessResolver, speechService),
            CreateSwitchFormHandler(telemetry, formMatcher, speechService)
        };
        var router = new FormVoiceCommandGlobalCommandRouter(handlers);
        var earconPlayer = Mock.Of<IEarconPlayer>();
        var closingReviewTurnFlow = new FormClosingReviewTurnFlow(
            speechService,
            new FormVoiceCommandGlobalCommandExecutionService(telemetry, router));
        var fieldHandler = CreateFieldInteractionHandler(
            telemetry,
            speechService,
            submissionService,
            router);
        var runtimeFactory = new FormDialogRuntimeFactory(transcriptParser);
        var sessionResultFactory = new FormVoiceCommandSessionResultFactory();
        var surfacePublisher = new FormVoiceCommandSessionSurfacePublisher(
            new ReferenceFormDefinitionBuilder(),
            new SpeechAssistantFormSurfacePublication(
                new FormSurfaceSnapshotAssembler(),
                new SpeechAssistantFormSurfaceStore()));
        var sessionLifecycle = FormVoiceCommandDialogSessionFixture.CreateLifecycle(
            telemetry,
            messageBus,
            runtimeFactory,
            surfacePublisher,
            speechService,
            earconPlayer);
        var sessionRunner = new FormVoiceCommandSessionRunner(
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
        var contextLoader = new FormVoiceCommandContextLoader(
            new FormVoiceCommandCatalogSnapshotLoader(
                mdaCatalog,
                Mock.Of<IVoiceDialogSettingsOverrideStore>(),
                NullLogger<FormVoiceCommandCatalogSnapshotLoader>.Instance),
            new FormVoiceCommandContractLoader(
                mdaFormContracts,
                NullLogger<FormVoiceCommandContractLoader>.Instance),
            new SharedVariableResolver(),
            new UserLanguageState(),
            new FixedWakeWordProvider(["Okay"]));

        return new FormVoiceCommandDialog(contextLoader, sessionRunner);
    }

    private static FormVoiceCommandSwitchFormHandler CreateSwitchFormHandler(
        IEvaluationTelemetry telemetry,
        IFormVoiceCommandFormMatcher formMatcher,
        IFormVoiceCommandSpeechService speechService)
        => new(
            new FormVoiceCommandSwitchFormNavigationExit(telemetry, speechService),
            new FormVoiceCommandSwitchFormTargetResolver(telemetry, formMatcher, speechService),
            new FormVoiceCommandSwitchFormPrerequisiteGuard(
                telemetry,
                speechService,
                new FormVoiceCommandSwitchFormPrerequisiteResolver()),
            new FormVoiceCommandSwitchFormConfirmationFlow(speechService));

    private static FormVoiceCommandFieldInteractionHandler CreateFieldInteractionHandler(
        IEvaluationTelemetry telemetry,
        IFormVoiceCommandSpeechService speechService,
        IFormVoiceCommandSubmissionService submissionService,
        IFormVoiceCommandGlobalCommandRouter commandRouter)
    {
        var commandExecutionService = new FormVoiceCommandGlobalCommandExecutionService(
            telemetry,
            commandRouter);
        var parser = new FormTranscriptParser(new YesNoTranscriptClassifier(), new ModeledNegationParticleResolver());
        var replayBuffer = new FormVoiceCommandSpokenOutputReplayBuffer();
        var errorHandlingService = new FormVoiceCommandFieldErrorHandlingService(
            telemetry,
            speechService,
            replayBuffer,
            new CaptureReplayPolicy());
        var digitsWorkflowService = FormFieldAccumulationTestFactory.CreateDigitsWorkflow(telemetry, speechService, parser);
        var ambiguityTelemetry = CreateInputVsCommandTelemetry(telemetry);
        var transcriptOrchestrator = new FormVoiceCommandFieldTranscriptOrchestrator(
            new FormVoiceCommandFieldTranscriptCapture(speechService, errorHandlingService),
            new FormVoiceCommandTranscriptInterpretationService(),
            new ParsedCommandBranch(
                commandExecutionService,
                errorHandlingService,
                ambiguityTelemetry,
                new FormVoiceCommandConfirmationDecisionService(
                    new FormVoiceCommandConfirmationTranscriptCapture(speechService),
                    new FormVoiceCommandConfirmationTranscriptInterpreter(
                        new FormVoiceCommandConfirmationCommandDecisionMapper(),
                        parser),
                    new FormVoiceCommandConfirmationMissingDecisionPolicy()),
                telemetry),
            new FormVoiceCommandFieldEntryDependencies(
                new FormVoiceCommandInputAvailabilityGuard(errorHandlingService),
                new FormVoiceCommandConfirmationTranscriptCapture(speechService),
                new FormVoiceCommandReadOnlyFieldSpeaker(speechService, replayBuffer)),
            new FormVoiceCommandFieldValueTranscriptRouter(
                new FormVoiceCommandDateComponentTranscriptBranch(
                    new DateComponentEntryWorkflowDriver(speechService, parser, parser)),
                new FormVoiceCommandDigitsTranscriptBranch(digitsWorkflowService),
                new FormVoiceCommandSpellingTranscriptBranch(CreateSpellingWorkflowService(telemetry, speechService, parser)),
                FormFieldAccumulationTestFactory.CreateSetBranch(telemetry, speechService, parser, commandExecutionService),
                new FormVoiceCommandAmbiguityTranscriptBranch(
                    new FormVoiceCommandAmbiguityResolver(),
                    errorHandlingService,
                    ambiguityTelemetry)));
        var presenter = new FormVoiceCommandConfirmationValuePresenter(
            speechService,
            new PhoneticSpellOutRenderer(EmbeddedFormTranscriptLexiconProvider.Instance));
        var confirmationDecisionService = CreateConfirmationDecisionService(speechService, parser);
        var repairActionFlow = new FormVoiceCommandConfirmationRepairActionFlow(telemetry, speechService, commandExecutionService);
        var spellingEscalationFlow = new FormVoiceCommandSpellingEscalationFlow(
            new SpellingConfidenceEscalationPolicy(),
            presenter,
            confirmationDecisionService,
            repairActionFlow,
            Mock.Of<IEarconPlayer>());

        var fieldApplyService = new FormVoiceCommandFieldApplyService(
            telemetry,
            telemetry,
            new FormVoiceCommandConfirmationHandler(
                presenter,
                confirmationDecisionService,
                repairActionFlow,
                new FormVoiceCommandConfirmedFieldCompletionFlow(
                    speechService,
                    Mock.Of<IEarconPlayer>(),
                    new FormClosingReviewTurnFlow(speechService, commandExecutionService)),
                errorHandlingService),
            new FormVoiceCommandAdditionalFieldProposalHandler(
                telemetry,
                new FormVoiceCommandConfirmationTranscriptCapture(speechService),
                new FormTranscriptParser(new YesNoTranscriptClassifier(), new ModeledNegationParticleResolver()),
                speechService),
            failureFlow: new(telemetry, errorHandlingService, presenter, spellingEscalationFlow, new FormRepairReasonResolver()));

        return new FormVoiceCommandFieldInteractionHandler(
            telemetry,
            speechService,
            transcriptOrchestrator,
            fieldApplyService,
            replayBuffer);
    }

    private static FormVoiceCommandConfirmationDecisionService CreateConfirmationDecisionService(
        IFormVoiceCommandSpeechService speechService,
        IFormTranscriptParser parser)
        => new(
            new FormVoiceCommandConfirmationTranscriptCapture(speechService),
            new FormVoiceCommandConfirmationTranscriptInterpreter(
                new FormVoiceCommandConfirmationCommandDecisionMapper(),
                parser),
            new FormVoiceCommandConfirmationMissingDecisionPolicy());

    private static FormVoiceCommandInputVsCommandTelemetry CreateInputVsCommandTelemetry(
        IEvaluationTelemetry telemetry)
        => new(telemetry, new InputVsCommandResolutionStrategyMapper());

    private static FormVoiceCommandSpellingWorkflowService CreateSpellingWorkflowService(
        IEvaluationTelemetry telemetry,
        IFormVoiceCommandSpeechService speechService,
        IFormTranscriptParser parser)
        => FormFieldAccumulationTestFactory.CreateSpellingWorkflow(
            speechService,
            telemetry,
            parser,
            FormFieldAccumulationTestFactory.CreateRenderer());

    private static bool ContainsNormalizedToken(string text, string token)
    {
        var normalized = TextNormalizer.NormalizeForPhraseMatching(text);
        var normalizedToken = TextNormalizer.NormalizeForPhraseMatching(token);
        return TextNormalizer.MatchesAsWordOrPhrase(normalized, normalizedToken);
    }

    private static ILanguageCatalog CreateLanguageCatalog()
    {
        return new VoiceInterfaceLanguageCatalog(
            new SupportedLanguages(
                VoiceInterfaceModelCatalog.DefaultLanguage,
                VoiceInterfaceModelCatalog.SupportedLanguages
                    .Select(isoCode => new SpeechSupportedLanguage(
                        isoCode,
                        ResolveLanguageEndonym(isoCode)))
                    .ToArray()));
    }

    private static string ResolveLanguageEndonym(string isoCode)
    {
        if (VoiceInterfaceModelCatalog.Resources.TryGetResourceText(
                $"voice.languageName.{isoCode}",
                isoCode,
                out var endonym))
        {
            return endonym;
        }

        return isoCode;
    }

    private static FormsCatalog CreateFormsCatalog()
    {
        return new FormsCatalog
        {
            SchemaVersion = "1",
            CatalogVersion = "1",
            GeneratedAt = "2026-01-01T00:00:00Z",
            Applications =
            [
                new ApplicationDescriptor
                {
                    ApplicationId = "short-form",
                    DisplayName = new LocalizedText { ["de"] = "Kurzformular" },
                    Description = new LocalizedText { ["de"] = "Kurzformular" },
                    SupportedLanguages = ["de"],
                    DefaultLanguage = "de",
                    Forms =
                    [
                        new FormDescriptor
                        {
                            FormId = FormId.From("short-form"),
                            DisplayName = new LocalizedText { ["de"] = "Kurzformular" },
                            Description = new LocalizedText { ["de"] = "Kurzformular" },
                            LatestContractVersion = "1",
                            AvailableContractVersions = ["1"]
                        }
                    ]
                }
            ]
        };
    }

    private static FormContract CreateShortFormContract()
    {
        return new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "short-form",
            FormId = FormId.From("short-form"),
            DisplayName = new LocalizedText { ["de"] = "Kurzformular" },
            SupportedLanguages = ["de"],
            EntryFieldGroupId = FieldGroupId.From("contact"),
            StrictLocalization = true,
            Variables =
            [
                CreateStringVariable("firstName"),
                CreateStringVariable("lastName"),
                CreateStringVariable("email"),
                CreateStringVariable("emailConfirm")
            ],
            Fields =
            [
                new FieldDefinition
                {
                    FieldId = FieldId.From("firstName"),
                    VariableId = VariableId.From("firstName"),
                    Label = new LocalizedText { ["de"] = "Vorname" }
                },
                new FieldDefinition
                {
                    FieldId = FieldId.From("lastName"),
                    VariableId = VariableId.From("lastName"),
                    Label = new LocalizedText { ["de"] = "Nachname" }
                },
                new FieldDefinition
                {
                    FieldId = FieldId.From("email"),
                    VariableId = VariableId.From("email"),
                    Label = new LocalizedText { ["de"] = "E-Mail" }
                },
                new FieldDefinition
                {
                    FieldId = FieldId.From("emailConfirm"),
                    VariableId = VariableId.From("emailConfirm"),
                    Label = new LocalizedText { ["de"] = "E-Mail wiederholen" }
                }
            ],
            FieldGroups =
            [
                new FieldGroupDefinition
                {
                    FieldGroupId = FieldGroupId.From("contact"),
                    Title = new LocalizedText { ["de"] = "Kontakt" },
                    Members =
                    [
                        new FieldGroupMember { Kind = "field", FieldId = FieldId.From("firstName") },
                        new FieldGroupMember { Kind = "field", FieldId = FieldId.From("lastName") },
                        new FieldGroupMember { Kind = "field", FieldId = FieldId.From("email") },
                        new FieldGroupMember { Kind = "field", FieldId = FieldId.From("emailConfirm") }
                    ]
                }
            ]
        };
    }

    internal static FormsCatalog CreateOneFieldDefinitions()
    {
        return new FormsCatalog
        {
            SchemaVersion = "1",
            CatalogVersion = "1",
            GeneratedAt = "2026-01-01T00:00:00Z",
            Applications =
            [
                new ApplicationDescriptor
                {
                    ApplicationId = "one-field",
                    DisplayName = new LocalizedText { ["de"] = "Ein Feld" },
                    Description = new LocalizedText { ["de"] = "Ein Feld" },
                    SupportedLanguages = ["de"],
                    DefaultLanguage = "de",
                    Forms =
                    [
                        new FormDescriptor
                        {
                            FormId = FormId.From("one-field"),
                            DisplayName = new LocalizedText { ["de"] = "Ein Feld" },
                            Description = new LocalizedText { ["de"] = "Ein Feld" },
                            LatestContractVersion = "1",
                            AvailableContractVersions = ["1"]
                        }
                    ]
                }
            ]
        };
    }

    internal static FormContract CreateOneFieldContract()
    {
        return new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "one-field",
            FormId = FormId.From("one-field"),
            DisplayName = new LocalizedText { ["de"] = "Ein Feld" },
            SupportedLanguages = ["de"],
            EntryFieldGroupId = FieldGroupId.From("main"),
            StrictLocalization = true,
            Variables =
            [
                CreateStringVariable("name")
            ],
            Fields =
            [
                new FieldDefinition
                {
                    FieldId = FieldId.From("name"),
                    VariableId = VariableId.From("name"),
                    Label = new LocalizedText { ["de"] = "Name" }
                }
            ],
            FieldGroups =
            [
                new FieldGroupDefinition
                {
                    FieldGroupId = FieldGroupId.From("main"),
                    Title = new LocalizedText { ["de"] = "Main" },
                    Members = [new FieldGroupMember { Kind = "field", FieldId = FieldId.From("name") }]
                }
            ]
        };
    }

    // Zwei aufeinanderfolgende Gruppen mit einer Auswahlbedingung im zweiten Feld machen den Erhalt über die Gruppengrenze prüfbar.
    private static FormContract CreateDiscoveryDemoContract()
    {
        return new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "discovery-demo",
            FormId = FormId.From("discovery-demo"),
            DisplayName = new LocalizedText { ["de"] = "Discovery Demo" },
            SupportedLanguages = ["de"],
            EntryFieldGroupId = FieldGroupId.From("root"),
            StrictLocalization = true,
            Variables =
            [
                CreateStringVariable("parkingNote"),
                CreateStringVariable("email")
            ],
            Fields =
            [
                new FieldDefinition
                {
                    FieldId = FieldId.From("parkingNote"),
                    VariableId = VariableId.From("parkingNote"),
                    Label = new LocalizedText { ["de"] = "Parkhinweis" }
                },
                new FieldDefinition
                {
                    FieldId = FieldId.From("email"),
                    VariableId = VariableId.From("email"),
                    Label = new LocalizedText { ["de"] = "E-Mail" }
                }
            ],
            FieldGroups =
            [
                new FieldGroupDefinition
                {
                    FieldGroupId = FieldGroupId.From("root"),
                    Title = new LocalizedText { ["de"] = "Gesamtformular" },
                    Members =
                    [
                        new FieldGroupMember { Kind = MemberKinds.FieldGroup, FieldGroupId = FieldGroupId.From("notes") },
                        new FieldGroupMember { Kind = MemberKinds.FieldGroup, FieldGroupId = FieldGroupId.From("contact") }
                    ]
                },
                new FieldGroupDefinition
                {
                    FieldGroupId = FieldGroupId.From("notes"),
                    Title = new LocalizedText { ["de"] = "Notizen" },
                    Members = [new FieldGroupMember { Kind = "field", FieldId = FieldId.From("parkingNote") }]
                },
                new FieldGroupDefinition
                {
                    FieldGroupId = FieldGroupId.From("contact"),
                    Title = new LocalizedText { ["de"] = "Kontakt" },
                    Members = [new FieldGroupMember { Kind = "field", FieldId = FieldId.From("email") }]
                }
            ],
            Constraints =
            [
                new ConstraintDefinition
                {
                    ConstraintId = "emailRequired",
                    Target = new ConstraintTargetRef
                    {
                        Kind = TargetKinds.Field,
                        FieldId = FieldId.From("email")
                    },
                    Severity = ConstraintSeverity.Error,
                    Code = "form.required",
                    Kind = ConstraintKind.Required,
                    Message = new LocalizedText { ["de"] = "Die E-Mail ist erforderlich." }
                }
            ]
        };
    }

    internal static FormContract CreateRequiredOneFieldContract()
    {
        var valueType = CreateValueType("string");

        return new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "one-field",
            FormId = FormId.From("one-field"),
            DisplayName = new LocalizedText { ["de"] = "Ein Feld" },
            SupportedLanguages = ["de"],
            EntryFieldGroupId = FieldGroupId.From("main"),
            StrictLocalization = true,
            Variables =
            [
                new VariableDefinition
                {
                    VariableId = VariableId.From("name"),
                    Name = "name",
                    ValueType = valueType
                }
            ],
            Fields =
            [
                new FieldDefinition
                {
                    FieldId = FieldId.From("name"),
                    VariableId = VariableId.From("name"),
                    Label = new LocalizedText { ["de"] = "Name" }
                }
            ],
            FieldGroups =
            [
                new FieldGroupDefinition
                {
                    FieldGroupId = FieldGroupId.From("main"),
                    Title = new LocalizedText { ["de"] = "Main" },
                    Members = [new FieldGroupMember { Kind = "field", FieldId = FieldId.From("name") }]
                }
            ],
            Constraints =
            [
                new ConstraintDefinition
                {
                    ConstraintId = "name_required",
                    Target = new ConstraintTargetRef { Kind = "field", FieldId = FieldId.From("name") },
                    Severity = ConstraintSeverity.Error,
                    Code = "form.required",
                    Message = new LocalizedText { ["de"] = "Name ist erforderlich." },
                    Kind = ConstraintKind.Required
                }
            ]
        };
    }

    internal static FormsCatalog CreateCatalogWithSettings(VoiceDialogSettings settings, params ApplicationDescriptor[] applications)
    {
        ArgumentNullException.ThrowIfNull(settings);

        return new FormsCatalog
        {
            SchemaVersion = "1",
            CatalogVersion = "1",
            GeneratedAt = "2026-01-01T00:00:00Z",
            VoiceDialogSettings = settings,
            Applications = applications.ToList()
        };
    }

    internal static ApplicationDescriptor CreateOneFieldApplication()
    {
        return new ApplicationDescriptor
        {
            ApplicationId = "one-field",
            DisplayName = new LocalizedText { ["de"] = "Ein Feld" },
            Description = new LocalizedText { ["de"] = "Ein Feld" },
            SupportedLanguages = ["de"],
            DefaultLanguage = "de",
            Forms =
            [
                new FormDescriptor
                {
                    FormId = FormId.From("one-field"),
                    DisplayName = new LocalizedText { ["de"] = "Ein Feld" },
                    Description = new LocalizedText { ["de"] = "Ein Feld" },
                    LatestContractVersion = "1",
                    AvailableContractVersions = ["1"]
                }
            ]
        };
    }

    private static FormsCatalog CreateSharedVariablesCatalog()
    {
        return new FormsCatalog
        {
            SchemaVersion = "1",
            CatalogVersion = "1",
            GeneratedAt = "2026-01-01T00:00:00Z",
            Applications =
            [
                new ApplicationDescriptor
                {
                    ApplicationId = "sample.multi",
                    DisplayName = new LocalizedText { ["de"] = "Multi" },
                    Description = new LocalizedText { ["de"] = "Multi" },
                    SupportedLanguages = ["de"],
                    DefaultLanguage = "de",
                    Forms =
                    [
                        new FormDescriptor
                        {
                            FormId = FormId.From("part1"),
                            DisplayName = new LocalizedText { ["de"] = "Teil 1" },
                            Description = new LocalizedText { ["de"] = "Teil 1" },
                            LatestContractVersion = "1",
                            AvailableContractVersions = ["1"]
                        },
                        new FormDescriptor
                        {
                            FormId = FormId.From("part2"),
                            DisplayName = new LocalizedText { ["de"] = "Teil 2" },
                            Description = new LocalizedText { ["de"] = "Teil 2" },
                            LatestContractVersion = "1",
                            AvailableContractVersions = ["1"],
                            PrerequisiteForms = ["part1"],
                            SharedVariables = ["email"]
                        }
                    ]
                }
            ]
        };
    }

    internal static FormsCatalog CreateCatalogForContract(FormContract contract)
    {
        ArgumentNullException.ThrowIfNull(contract);
        var defaultLanguage = contract.DefaultLanguage
            ?? contract.SupportedLanguages.FirstOrDefault()
            ?? "de";

        return new FormsCatalog
        {
            SchemaVersion = "1",
            CatalogVersion = "1",
            GeneratedAt = "2026-01-01T00:00:00Z",
            Applications =
            [
                new ApplicationDescriptor
                {
                    ApplicationId = contract.ApplicationId,
                    DisplayName = contract.DisplayName ?? new LocalizedText { ["de"] = contract.FormId },
                    Description = contract.Description ?? new LocalizedText { ["de"] = contract.FormId },
                    SupportedLanguages = contract.SupportedLanguages,
                    DefaultLanguage = defaultLanguage,
                    Forms =
                    [
                        new FormDescriptor
                        {
                            FormId = contract.FormId,
                            DisplayName = contract.DisplayName ?? new LocalizedText { ["de"] = contract.FormId },
                            Description = contract.Description ?? new LocalizedText { ["de"] = contract.FormId },
                            LatestContractVersion = contract.ContractVersion,
                            AvailableContractVersions = [contract.ContractVersion]
                        }
                    ]
                }
            ]
        };
    }

    private static FormContract CreateSharedVariablesTargetContract()
    {
        var valueType = CreateValueType("string");

        return new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "sample.multi",
            FormId = FormId.From("part2"),
            DisplayName = new LocalizedText { ["de"] = "Teil 2" },
            SupportedLanguages = ["de"],
            EntryFieldGroupId = FieldGroupId.From("main"),
            StrictLocalization = true,
            Variables =
            [
                new VariableDefinition
                {
                    VariableId = VariableId.From("email"),
                    Name = "email",
                    ValueType = valueType
                }
            ],
            Fields =
            [
                new FieldDefinition
                {
                    FieldId = FieldId.From("email"),
                    VariableId = VariableId.From("email"),
                    Label = new LocalizedText { ["de"] = "E-Mail" }
                }
            ],
            FieldGroups =
            [
                new FieldGroupDefinition
                {
                    FieldGroupId = FieldGroupId.From("main"),
                    Title = new LocalizedText { ["de"] = "Main" },
                    Members = [new FieldGroupMember { Kind = "field", FieldId = FieldId.From("email") }]
                }
            ],
            Constraints =
            [
                new ConstraintDefinition
                {
                    ConstraintId = "email_required",
                    Target = new ConstraintTargetRef { Kind = "field", FieldId = FieldId.From("email") },
                    Severity = ConstraintSeverity.Error,
                    Code = "form.required",
                    Message = new LocalizedText { ["de"] = "E-Mail ist erforderlich." },
                    Kind = ConstraintKind.Required
                }
            ]
        };
    }

    internal static JsonElement CreateValueType(string kind)
    {
        using var doc = JsonDocument.Parse($"{{\"kind\":\"{kind}\"}}");
        return doc.RootElement.Clone();
    }

    private static JsonElement CreateStringValueTypeWithFormatHint(string formatHint)
    {
        using var doc = JsonDocument.Parse($$"""{"kind":"string","formatHint":"{{formatHint}}"}""");
        return doc.RootElement.Clone();
    }

    internal static VariableDefinition CreateStringVariable(string variableId, string? formatHint = null)
    {
        return new VariableDefinition
        {
            VariableId = VariableId.From(variableId),
            Name = variableId,
            ValueType = formatHint is null
                ? CreateValueType("string")
                : CreateStringValueTypeWithFormatHint(formatHint)
        };
    }

    internal static JsonElement GetTaskEndData(IReadOnlyList<StructuredLogEntry> entries)
    {
        var taskEndEntry = Assert.Single(
            entries,
            entry => string.Equals(entry.Values["event"] as string, "task_end", StringComparison.Ordinal));
        var taskEndData = Assert.IsType<string>(taskEndEntry.Values["data"]);
        using var taskEndJson = JsonDocument.Parse(taskEndData);
        return taskEndJson.RootElement.Clone();
    }

    internal static FormContract CreateInputModeContract(params string[] preferredInputModes)
        => CreateInputModeContractCore(formatHint: null, preferredInputModes);

    internal static FormContract CreateDigitFriendlyInputModeContract(params string[] preferredInputModes)
        => CreateInputModeContractCore(formatHint: "phone", preferredInputModes);

    private static FormContract CreateInputModeContractCore(string? formatHint, params string[] preferredInputModes)
    {
        return new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "one-field",
            FormId = FormId.From("one-field"),
            DisplayName = new LocalizedText { ["de"] = "Ein Feld" },
            SupportedLanguages = ["de"],
            EntryFieldGroupId = FieldGroupId.From("main"),
            StrictLocalization = true,
            Variables = [CreateStringVariable("name", formatHint)],
            Fields =
            [
                new FieldDefinition
                {
                    FieldId = FieldId.From("name"),
                    VariableId = VariableId.From("name"),
                    Label = new LocalizedText { ["de"] = "Name" },
                    PreferredInputModes = preferredInputModes.ToList(),
                    Editability = FieldEditability.UserEditable
                }
            ],
            FieldGroups =
            [
                new FieldGroupDefinition
                {
                    FieldGroupId = FieldGroupId.From("main"),
                    Title = new LocalizedText { ["de"] = "Main" },
                    Members = [new FieldGroupMember { Kind = "field", FieldId = FieldId.From("name") }]
                }
            ]
        };
    }

    // Die Bedingung ^Marta$ verlangt genaue Großschreibung. Der Test gibt sie beim Buchstabieren ausdrücklich vor.
    private static FormContract CreateCaseSensitiveNameContract()
    {
        var contract = CreateInputModeContract(InputModes.Voice, InputModes.Spelling);
        contract.Constraints =
        [
            new ConstraintDefinition
            {
                ConstraintId = "namePattern",
                Target = new ConstraintTargetRef { Kind = TargetKinds.Field, FieldId = FieldId.From("name") },
                Severity = ConstraintSeverity.Error,
                Code = "form.pattern.invalid",
                Message = new LocalizedText { ["de"] = "Der Name ist ungültig." },
                Kind = ConstraintKind.Pattern,
                AdditionalProperties = new Dictionary<string, JsonElement>
                {
                    ["pattern"] = JsonSerializer.SerializeToDocument("^Marta$").RootElement
                }
            }
        ];
        return contract;
    }

    // Moduswechsel, Buchstabierung und Wertbestätigung laufen gemeinsam; ab3 muss als Buchstabierergebnis samt Moduswechsel erfasst werden.
    [Fact]
    public async Task ExecuteAsync_WhenSpellingModeSwitchedOnThenSpelled_CapturesCanonicalSpellingValue()
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var mdaCatalog = new FixedFormsCatalogDataClient(CreateOneFieldDefinitions());
        var mdaFormContracts = new FixedMdaFormContractDataClient(CreateInputModeContract(InputModes.Voice, InputModes.Spelling));
        var telemetryLogger = new StructuredCapturingLogger<EvaluationTelemetry>();
        var telemetry = new RecordingEvaluationTelemetry(CreateTelemetry(
            telemetryLogger));

        await EnqueueUtterancesAsync(speechClient, 6);
        speechClient.EnqueueTranscript("befehl buchstabieren an");
        speechClient.EnqueueTranscript("a wie anton b wie berta drei");
        // Das erste leere Erkennungsergebnis lässt die Zeichensammlung offen und fragt nach; erst das zweite aufeinanderfolgende leere Ergebnis schließt sie ab.
        speechClient.EnqueueTranscript(string.Empty);
        speechClient.EnqueueTranscript(string.Empty);
        speechClient.EnqueueTranscript("übernehmen");
        speechClient.EnqueueTranscript("absenden");

        var dialog = CreateDialog(messageBus, speechClient, tts, mdaCatalog, mdaFormContracts, telemetry);

        var result = await dialog.ExecuteAsync(
            "de",
            "one-field",
            formId: null,
            SpeechAssistantApplicationSessionState.Empty,
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
            CancellationToken.None);

        Assert.True(result.WasSubmitted);
        Assert.Equal("ab3", result.ValuesByVariableId["name"]);

        Assert.Contains(tts.Calls, call => call.Text.StartsWith("Buchstabiermodus aktiv.", StringComparison.Ordinal));

        Assert.Contains(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackInputModeChanged)
                && call.StringArguments.SequenceEqual(["name", InputModes.Voice, InputModes.Spelling, TelemetryInputModeTriggers.ExplicitCommand]));

        Assert.Contains(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackFieldAttempt)
                && call.StringArguments.Contains(InputModes.Spelling)
                && call.StringArguments.Contains(bool.TrueString));
    }

    // Der Buchstabierablauf bildet Marta mit großem M. Die angeforderte phonetische Rückmeldung muss diese Großschreibung benennen.
    [Fact]
    public async Task ExecuteAsync_WhenUppercaseSpelled_PassesCaseSensitivePatternGate()
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var mdaCatalog = new FixedFormsCatalogDataClient(CreateOneFieldDefinitions());
        var mdaFormContracts = new FixedMdaFormContractDataClient(CreateCaseSensitiveNameContract());
        var telemetryLogger = new StructuredCapturingLogger<EvaluationTelemetry>();
        var telemetry = new RecordingEvaluationTelemetry(CreateTelemetry(
            telemetryLogger));

        await EnqueueUtterancesAsync(speechClient, 6);
        speechClient.EnqueueTranscript("befehl buchstabieren an");
        speechClient.EnqueueTranscript("großes m wie martha a wie anton r wie richard t wie theodor a wie anton");
        speechClient.EnqueueTranscript(string.Empty);
        speechClient.EnqueueTranscript(string.Empty);
        speechClient.EnqueueTranscript("übernehmen");
        speechClient.EnqueueTranscript("absenden");

        var dialog = CreateDialog(messageBus, speechClient, tts, mdaCatalog, mdaFormContracts, telemetry);

        var executionTask = dialog.ExecuteAsync(
            "de",
            "one-field",
            formId: null,
            SpeechAssistantApplicationSessionState.Empty,
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
            CancellationToken.None);

        var completedTask = await Task.WhenAny(executionTask, Task.Delay(DialogExecutionTimeout));
        if (!ReferenceEquals(executionTask, completedTask))
        {
            var prompts = string.Join(" || ", tts.Calls.Select(call => call.Text));
            throw new Xunit.Sdk.XunitException(
                $"Uppercase-spelling pattern-gate dialog timed out. RecordCallCount={speechClient.RecordCallCount}, Prompts={prompts}");
        }

        var result = await executionTask;

        Assert.True(result.WasSubmitted, $"Prompts={string.Join(" || ", tts.Calls.Select(call => call.Text))}");
        Assert.Equal("Marta", result.ValuesByVariableId["name"]);

        Assert.Contains(
            tts.Calls,
            call => call.Text.Contains("großes M wie Martha", StringComparison.Ordinal));
    }

    // Im wörtlichen Modus bleibt unverankertes weiter Feldinhalt und darf weder ein Kommando noch eine Ablehnungsansage auslösen.
    // Nur vier Aufnahmen sind bereitgestellt: Moduswechsel, Wert, Bestätigung und Absenden. Eine unerwartete weitere Aufnahme würde auf Eingabe warten.
    [Fact]
    public async Task ExecuteAsync_WhenLiteralModeActive_CapturesCommandWordAsValueUntilLiteralOff()
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var mdaCatalog = new FixedFormsCatalogDataClient(CreateOneFieldDefinitions());
        var mdaFormContracts = new FixedMdaFormContractDataClient(CreateInputModeContract(InputModes.Voice, InputModes.Literal));
        var telemetryLogger = new StructuredCapturingLogger<EvaluationTelemetry>();
        var telemetry = new RecordingEvaluationTelemetry(CreateTelemetry(
            telemetryLogger));

        await EnqueueUtterancesAsync(speechClient, 4);
        speechClient.EnqueueTranscript("befehl wörtlich an");
        speechClient.EnqueueTranscript("weiter");
        speechClient.EnqueueTranscript("übernehmen");
        speechClient.EnqueueTranscript("absenden");

        var dialog = CreateDialog(messageBus, speechClient, tts, mdaCatalog, mdaFormContracts, telemetry);

        var result = await dialog.ExecuteAsync(
            "de",
            "one-field",
            formId: null,
            SpeechAssistantApplicationSessionState.Empty,
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
            CancellationToken.None);

        Assert.True(result.WasSubmitted);
        Assert.Equal(4, speechClient.RecordCallCount);

        Assert.Equal("weiter", result.ValuesByVariableId["name"], ignoreCase: true);

        Assert.DoesNotContain(tts.Calls, call => call.Text.Contains("Wörtlichmodus", StringComparison.Ordinal) && call.Text.Contains("blockiert", StringComparison.Ordinal));

        Assert.Contains(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackInputModeChanged)
                && call.StringArguments.SequenceEqual(["name", InputModes.Voice, InputModes.Literal, TelemetryInputModeTriggers.ExplicitCommand]));

        Assert.DoesNotContain(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackGlobalCommand)
                && call.StringArguments.Contains(GlobalCommandIds.Next));

        Assert.Contains(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackFieldAttempt)
                && call.StringArguments.Contains("name")
                && call.StringArguments.Contains(bool.TrueString));
    }

    // Wörtliche Eingabe ohne Anker bleibt vollständig erhalten, auch wenn sie eingabe enthält. Verankerte Kommandos werden gesondert geprüft.
    [Theory]
    [InlineData("weiter", "weiter")]
    [InlineData("eingabe weiter", "eingabe weiter")]
    public async Task ExecuteAsync_WhenLiteralModeActive_CapturesUtteranceAsValue(
        string spokenUtterance,
        string expectedStoredValue)
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var mdaCatalog = new FixedFormsCatalogDataClient(CreateOneFieldDefinitions());
        var mdaFormContracts = new FixedMdaFormContractDataClient(CreateInputModeContract(InputModes.Voice, InputModes.Literal));
        var telemetryLogger = new StructuredCapturingLogger<EvaluationTelemetry>();
        var telemetry = new RecordingEvaluationTelemetry(CreateTelemetry(
            telemetryLogger));

        await EnqueueUtterancesAsync(speechClient, 4);
        speechClient.EnqueueTranscript("befehl wörtlich an");
        speechClient.EnqueueTranscript(spokenUtterance);
        speechClient.EnqueueTranscript("übernehmen");
        speechClient.EnqueueTranscript("absenden");

        var dialog = CreateDialog(messageBus, speechClient, tts, mdaCatalog, mdaFormContracts, telemetry);

        var result = await dialog.ExecuteAsync(
            "de",
            "one-field",
            formId: null,
            SpeechAssistantApplicationSessionState.Empty,
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
            CancellationToken.None);

        Assert.True(result.WasSubmitted);
        Assert.Equal(4, speechClient.RecordCallCount);
        Assert.Equal(expectedStoredValue, result.ValuesByVariableId["name"], ignoreCase: true);

        Assert.DoesNotContain(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackGlobalCommand)
                && call.StringArguments.Contains(GlobalCommandIds.Next));
    }

    // Auch im wörtlichen Modus führen Okay oder befehl vor weiter zum Kommando statt zur Wertübernahme.
    [Theory]
    [InlineData("okay weiter")]
    [InlineData("befehl weiter")]
    public async Task ExecuteAsync_WhenLiteralModeActive_AnchoredOrPrefixedCommandExecutesInsteadOfCapture(
        string commandUtterance)
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var mdaCatalog = new FixedFormsCatalogDataClient(CreateOneFieldDefinitions());
        var mdaFormContracts = new FixedMdaFormContractDataClient(CreateInputModeContract(InputModes.Voice, InputModes.Literal));
        var telemetryLogger = new StructuredCapturingLogger<EvaluationTelemetry>();
        var telemetry = new RecordingEvaluationTelemetry(CreateTelemetry(
            telemetryLogger));

        await EnqueueUtterancesAsync(speechClient, 3);
        speechClient.EnqueueTranscript("befehl wörtlich an");
        speechClient.EnqueueTranscript(commandUtterance);
        speechClient.EnqueueTranscript("absenden");

        var dialog = CreateDialog(messageBus, speechClient, tts, mdaCatalog, mdaFormContracts, telemetry);

        var result = await dialog.ExecuteAsync(
            "de",
            "one-field",
            formId: null,
            SpeechAssistantApplicationSessionState.Empty,
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
            CancellationToken.None);

        Assert.True(result.WasSubmitted);
        Assert.Equal(2, speechClient.RecordCallCount);

        Assert.Contains(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackGlobalCommand)
                && call.StringArguments.Contains(GlobalCommandIds.Next));

        Assert.False(
            result.ValuesByVariableId.TryGetValue("name", out var stored)
                && stored.Contains("weiter", StringComparison.OrdinalIgnoreCase),
            $"The anchored command must not be captured as the literal field value; stored='{stored}'.");
    }

    // Ein ausdrücklich verankerter Ausstieg beendet den wörtlichen Modus. Anschließend wird der normale Sprachwert Max übernommen.
    [Theory]
    [InlineData("befehl wörtlich aus")]
    [InlineData("befehl literal aus")]
    public async Task ExecuteAsync_WhenLiteralModeActive_LiteralOffExitsAndRestoresCommandBehavior(
        string exitUtterance)
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var mdaCatalog = new FixedFormsCatalogDataClient(CreateOneFieldDefinitions());
        var mdaFormContracts = new FixedMdaFormContractDataClient(CreateInputModeContract(InputModes.Voice, InputModes.Literal));
        var telemetryLogger = new StructuredCapturingLogger<EvaluationTelemetry>();
        var telemetry = new RecordingEvaluationTelemetry(CreateTelemetry(
            telemetryLogger));

        await EnqueueUtterancesAsync(speechClient, 5);
        speechClient.EnqueueTranscript("befehl wörtlich an");
        speechClient.EnqueueTranscript(exitUtterance);
        speechClient.EnqueueTranscript("Max");
        speechClient.EnqueueTranscript("übernehmen");
        speechClient.EnqueueTranscript("absenden");

        var dialog = CreateDialog(messageBus, speechClient, tts, mdaCatalog, mdaFormContracts, telemetry);

        var result = await dialog.ExecuteAsync(
            "de",
            "one-field",
            formId: null,
            SpeechAssistantApplicationSessionState.Empty,
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
            CancellationToken.None);

        Assert.True(result.WasSubmitted);
        Assert.Equal(5, speechClient.RecordCallCount);

        Assert.Equal("Max", result.ValuesByVariableId["name"]);

        Assert.Contains(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackInputModeChanged)
                && call.StringArguments.SequenceEqual(["name", InputModes.Voice, InputModes.Literal, TelemetryInputModeTriggers.ExplicitCommand]));
        Assert.Contains(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackInputModeChanged)
                && call.StringArguments.SequenceEqual(["name", InputModes.Literal, InputModes.Voice, TelemetryInputModeTriggers.ExplicitCommand]));
    }

    // Die Ziffernblöcke 123 und 45 werden gesammelt; das Löschen des letzten Blocks muss den Wert 123 für die Bestätigung zurücklassen.
    // funf ist hier die normalisierte Fixtureform von fünf.
    [Fact]
    public async Task ExecuteAsync_WhenDigitsModeWithCorrection_CapturesCorrectedDigitValue()
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var mdaCatalog = new FixedFormsCatalogDataClient(CreateOneFieldDefinitions());
        var mdaFormContracts = new FixedMdaFormContractDataClient(CreateDigitFriendlyInputModeContract(InputModes.Voice, InputModes.Digits));
        var telemetryLogger = new StructuredCapturingLogger<EvaluationTelemetry>();
        var telemetry = new RecordingEvaluationTelemetry(CreateTelemetry(
            telemetryLogger));

        // Sieben Aufnahmen sind vorgesehen; eine unerwartete achte würde auf weitere Eingabe warten.
        await EnqueueUtterancesAsync(speechClient, 7);
        speechClient.EnqueueTranscript("befehl ziffernmodus");
        speechClient.EnqueueTranscript("eins zwei drei");
        speechClient.EnqueueTranscript("vier funf");
        speechClient.EnqueueTranscript("letzten Block löschen");
        speechClient.EnqueueTranscript("weiter");
        speechClient.EnqueueTranscript("übernehmen");
        speechClient.EnqueueTranscript("absenden");

        var dialog = CreateDialog(messageBus, speechClient, tts, mdaCatalog, mdaFormContracts, telemetry);

        var result = await dialog.ExecuteAsync(
            "de",
            "one-field",
            formId: null,
            SpeechAssistantApplicationSessionState.Empty,
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
            CancellationToken.None);

        Assert.True(result.WasSubmitted);
        Assert.Equal(7, speechClient.RecordCallCount);
        Assert.Equal("123", result.ValuesByVariableId["name"]);

        Assert.Contains(tts.Calls, call => call.Text == "Ziffernmodus aktiv.");

        Assert.Contains(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackInputModeChanged)
                && call.StringArguments.SequenceEqual(["name", InputModes.Voice, InputModes.Digits, TelemetryInputModeTriggers.ExplicitCommand]));

        Assert.Contains(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackFieldAttempt)
                && call.StringArguments.Contains(InputModes.Digits)
                && call.StringArguments.Contains(bool.TrueString));
    }

    // Eine bevorzugte Zifferneingabe ist noch keine Zulassung. Ohne passenden Feldtyp muss der Modus unverändert bleiben und die Ablehnung auf Tastatureingabe verweisen.
    [Fact]
    public async Task ExecuteAsync_WhenDigitsCommandIsDeniedForTheFieldType_ModeStaysVoiceAndDialogContinues()
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var mdaCatalog = new FixedFormsCatalogDataClient(CreateOneFieldDefinitions());
        var mdaFormContracts = new FixedMdaFormContractDataClient(CreateInputModeContract(InputModes.Voice, InputModes.Digits));
        var telemetryLogger = new StructuredCapturingLogger<EvaluationTelemetry>();
        var telemetry = new RecordingEvaluationTelemetry(CreateTelemetry(
            telemetryLogger));

        await EnqueueUtterancesAsync(speechClient, 10);
        speechClient.EnqueueTranscript("befehl ziffernmodus");
        speechClient.EnqueueTranscript("Max");
        speechClient.EnqueueTranscript("übernehmen");
        speechClient.EnqueueTranscript("absenden");

        var dialog = CreateDialog(messageBus, speechClient, tts, mdaCatalog, mdaFormContracts, telemetry);

        var result = await dialog.ExecuteAsync(
            "de",
            "one-field",
            formId: null,
            SpeechAssistantApplicationSessionState.Empty,
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
            CancellationToken.None);

        Assert.True(result.WasSubmitted, $"Prompts={string.Join(" || ", tts.Calls.Select(call => call.Text))}");
        Assert.Equal("Max", result.ValuesByVariableId["name"]);

        Assert.Contains(
            tts.Calls,
            call => call.Text == "Dieser Eingabemodus ist für dieses Feld nicht verfügbar. Sie können die Tastatur nutzen.");
        Assert.DoesNotContain(tts.Calls, call => call.Text == "Ziffernmodus aktiv.");

        Assert.Contains(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackConstraintViolation)
                && call.StringArguments.Contains(InputModeAdmissionErrorCodes.InputModeUnavailable));
        Assert.DoesNotContain(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackInputModeChanged)
                && call.StringArguments.Contains(InputModes.Digits));

        Assert.Contains(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackFieldAttempt)
                && call.StringArguments.Contains(InputModes.Voice)
                && call.StringArguments.Contains(bool.TrueString));
    }

    private const string SensitiveSentinel = "SENSITIVE-E2E-7F3A9C21-4B62-44D0-A913-0E2E5C0FFEE1";

    // Am einzigen Feld ohne Spracheingabe soll die Ablehnung einmal erscheinen. Danach wartet der Dialog neutral auf Kommandos; eingespeiste Stille darf keine Nichtverstehensmeldung auslösen.
    [Fact]
    public async Task ExecuteAsync_WhenOnlyFieldIsVoiceForbidden_DenialOnceThenCommandParkReachesCancel()
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var mdaCatalog = new FixedFormsCatalogDataClient(CreateOneFieldDefinitions());
        var mdaFormContracts = new FixedMdaFormContractDataClient(CreateSingleForbiddenFieldContract());
        var telemetryLogger = new StructuredCapturingLogger<EvaluationTelemetry>();
        var telemetry = new RecordingEvaluationTelemetry(CreateTelemetry(
            telemetryLogger));

        await EnqueueUtterancesAsync(speechClient, 8);
        speechClient.EnqueueNoSpeechDetected();
        speechClient.EnqueueTranscript("befehl abbrechen");
        speechClient.EnqueueTranscript("ja");

        var dialog = CreateDialog(messageBus, speechClient, tts, mdaCatalog, mdaFormContracts, telemetry);

        var result = await dialog.ExecuteAsync(
            "de",
            "one-field",
            formId: null,
            SpeechAssistantApplicationSessionState.Empty,
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
            CancellationToken.None);

        Assert.True(result.WasCancelled, $"Prompts={string.Join(" || ", tts.Calls.Select(call => call.Text))}");

        Assert.Equal(
            1,
            tts.Calls.Count(call => call.Text.StartsWith(
                "Für dieses Feld ist Spracheingabe deaktiviert.",
                StringComparison.Ordinal)));

        Assert.Contains(
            tts.Calls,
            call => call.Text.StartsWith("Ich warte auf einen Befehl.", StringComparison.Ordinal));
        Assert.DoesNotContain(
            tts.Calls,
            call => call.Text.Contains("nicht verstanden", StringComparison.Ordinal));
        Assert.Equal(
            1,
            telemetry.Calls.Count(call => call.Method == nameof(RecordingEvaluationTelemetry.TrackFieldAttempt)
                && call.StringArguments.Contains("name")));
    }

    private static FormContract CreateSingleForbiddenFieldContract()
    {
        var contract = CreateInputModeContract(InputModes.Voice, InputModes.Keyboard);
        contract.Variables[0].PrivacyClass = PrivacyClass.Secret;
        contract.Variables[0].SensitiveDataPolicy = new SensitiveDataPolicy
        {
            VoiceInputPolicy = SensitiveDataPolicyDefaults.VoiceInputForbidden,
            SilentInputFallback = SensitiveDataPolicyDefaults.SilentInputFallbackKeyboard
        };
        return contract;
    }


    // In diesem sensiblen Feld erlaubt die modellierte Eingaberegel direktes Buchstabieren. Die spätere Zustimmung zum Vorlesen ist davon unabhängig.
    [Fact]
    public async Task ExecuteAsync_WhenSpellingCommandOnSensitiveField_NoConsentQuestionAndOneSpellingTurnOpens()
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var mdaCatalog = new FixedFormsCatalogDataClient(CreateOneFieldDefinitions());
        var mdaFormContracts = new FixedMdaFormContractDataClient(CreateConsentGatedVoiceFirstContract());
        var telemetryLogger = new StructuredCapturingLogger<EvaluationTelemetry>();
        var telemetry = new RecordingEvaluationTelemetry(CreateTelemetry(
            telemetryLogger));

        await EnqueueUtterancesAsync(speechClient, 10);
        speechClient.EnqueueTranscript("befehl buchstabieren");
        speechClient.EnqueueTranscript("anton");
        speechClient.EnqueueTranscript("fertig");
        speechClient.EnqueueTranscript("nein");
        speechClient.EnqueueTranscript("übernehmen");
        speechClient.EnqueueTranscript("absenden");

        var dialog = CreateDialog(messageBus, speechClient, tts, mdaCatalog, mdaFormContracts, telemetry);

        var result = await dialog.ExecuteAsync(
            "de",
            "one-field",
            formId: null,
            SpeechAssistantApplicationSessionState.Empty,
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
            CancellationToken.None);

        Assert.True(result.WasSubmitted, $"Prompts={string.Join(" || ", tts.Calls.Select(call => call.Text))}");
        Assert.Equal("a", result.ValuesByVariableId["secret"]);

        var prompts = tts.Calls.Select(call => call.Text).ToArray();
        Assert.DoesNotContain(
            prompts,
            text => text.StartsWith("Dieses Feld ist vertraulich.", StringComparison.Ordinal));
        Assert.Single(
            prompts,
            text => text.StartsWith("Buchstabiermodus aktiv.", StringComparison.Ordinal));
        Assert.DoesNotContain(
            prompts,
            text => text.StartsWith("Buchstabieren Sie weiter", StringComparison.Ordinal));
        Assert.DoesNotContain(prompts, text => text.Contains("nicht verfügbar", StringComparison.Ordinal));

        Assert.Contains(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackInputModeChanged)
                && call.StringArguments.Contains(InputModes.Spelling));
    }

    private static FormContract CreateConsentGatedVoiceFirstContract()
    {
        var contract = CreateReadbackOptInContract();
        contract.Fields[0].PreferredInputModes = [InputModes.Voice, InputModes.Keyboard];
        return contract;
    }


    // Die Eingaberegel erlaubt die Mikrofonaufnahme dieses sensiblen Feldes; nach abgelehnter Vorlesezustimmung folgt eine maskierte Bestätigung.
    [Fact]
    public async Task ExecuteAsync_WhenSensitiveFieldIsCaptured_NoConsentQuestionSoundsAndValueCommits()
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var mdaCatalog = new FixedFormsCatalogDataClient(CreateOneFieldDefinitions());
        var mdaFormContracts = new FixedMdaFormContractDataClient(CreateConsentGatedContract());
        var telemetryLogger = new StructuredCapturingLogger<EvaluationTelemetry>();
        var telemetry = new RecordingEvaluationTelemetry(CreateTelemetry(
            telemetryLogger));

        await EnqueueUtterancesAsync(speechClient, 8);
        speechClient.EnqueueTranscript("g wie gustav");
        speechClient.EnqueueTranscript("fertig");
        speechClient.EnqueueTranscript("nein");
        speechClient.EnqueueTranscript("übernehmen");
        speechClient.EnqueueTranscript("absenden");

        var dialog = CreateDialog(messageBus, speechClient, tts, mdaCatalog, mdaFormContracts, telemetry);

        var executionTask = dialog.ExecuteAsync(
            "de",
            "one-field",
            formId: null,
            SpeechAssistantApplicationSessionState.Empty,
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
            CancellationToken.None);

        var completedTask = await Task.WhenAny(executionTask, Task.Delay(DialogExecutionTimeout));
        if (!ReferenceEquals(executionTask, completedTask))
        {
            var prompts = string.Join(" || ", tts.Calls.Select(call => call.Text));
            throw new Xunit.Sdk.XunitException(
                $"Sensitive-field dialog timed out. RecordCallCount={speechClient.RecordCallCount}, Prompts={prompts}");
        }

        var result = await executionTask;

        Assert.True(result.WasSubmitted, $"Prompts={string.Join(" || ", tts.Calls.Select(call => call.Text))}");
        Assert.False(string.IsNullOrWhiteSpace(result.ValuesByVariableId["secret"]));

        Assert.DoesNotContain(
            tts.Calls,
            call => call.Text.StartsWith("Dieses Feld ist vertraulich.", StringComparison.Ordinal));
        Assert.DoesNotContain(
            tts.Calls,
            call => call.Text.StartsWith("In Ordnung. Sie können den Wert", StringComparison.Ordinal));
        Assert.DoesNotContain(tts.Calls, call => call.Text.Contains("nicht verfügbar", StringComparison.Ordinal));
    }

    private static FormContract CreateConsentGatedContract()
    {
        var contract = CreateReadbackOptInContract();
        contract.Fields[0].PreferredInputModes = [InputModes.Spelling, InputModes.Keyboard];
        return contract;
    }


    // Das erste Feld ohne Spracheingabe wird einmal erklärt und übersprungen. Der nächste gesprochene Wert gehört zum zweiten Feld.
    [Fact]
    public async Task ExecuteAsync_WhenVoiceInputForbiddenFieldIsDeniedOnce_DialogAdvancesWithoutRecording()
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var mdaCatalog = new FixedFormsCatalogDataClient(CreateOneFieldDefinitions());
        var mdaFormContracts = new FixedMdaFormContractDataClient(CreateForbiddenThenTextContract());
        var telemetryLogger = new StructuredCapturingLogger<EvaluationTelemetry>();
        var telemetry = new RecordingEvaluationTelemetry(CreateTelemetry(
            telemetryLogger));

        await EnqueueUtterancesAsync(speechClient, 8);
        speechClient.EnqueueTranscript("Max");
        speechClient.EnqueueTranscript("übernehmen");
        speechClient.EnqueueTranscript("absenden");

        var dialog = CreateDialog(messageBus, speechClient, tts, mdaCatalog, mdaFormContracts, telemetry);

        var result = await dialog.ExecuteAsync(
            "de",
            "one-field",
            formId: null,
            SpeechAssistantApplicationSessionState.Empty,
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
            CancellationToken.None);

        Assert.True(result.WasSubmitted, $"Prompts={string.Join(" || ", tts.Calls.Select(call => call.Text))}");
        Assert.Equal("Max", result.ValuesByVariableId["name"]);

        Assert.Equal(
            1,
            tts.Calls.Count(call => call.Text.StartsWith(
                "Für dieses Feld ist Spracheingabe deaktiviert.",
                StringComparison.Ordinal)));
        Assert.Equal(
            1,
            telemetry.Calls.Count(call => call.Method == nameof(RecordingEvaluationTelemetry.TrackFieldAttempt)
                && call.StringArguments.Contains("name")));
    }

    private static FormContract CreateForbiddenThenTextContract()
    {
        var contract = CreateInputModeContract(InputModes.Voice, InputModes.Keyboard);
        contract.Variables.Insert(0, new VariableDefinition
        {
            VariableId = VariableId.From("secret"),
            Name = "secret",
            PrivacyClass = PrivacyClass.Secret,
            SensitiveDataPolicy = new SensitiveDataPolicy
            {
                VoiceInputPolicy = SensitiveDataPolicyDefaults.VoiceInputForbidden,
                SilentInputFallback = SensitiveDataPolicyDefaults.SilentInputFallbackKeyboard
            },
            ValueType = CreateValueType("string")
        });
        contract.Fields.Insert(0, new FieldDefinition
        {
            FieldId = FieldId.From("secretField"),
            VariableId = VariableId.From("secret"),
            Label = new LocalizedText { ["de"] = "Geheimnis" },
            Editability = FieldEditability.UserEditable
        });
        contract.FieldGroups[0].Members.Insert(0, new FieldGroupMember { Kind = "field", FieldId = FieldId.From("secretField") });
        return contract;
    }


    // Die zugelassene Tastaturanforderung beendet den Sprachdialog mit Feldkennung und Übergabewunsch, ohne das Formular abzusenden.
    [Fact]
    public async Task ExecuteAsync_WhenKeyboardModeIsRequested_DialogEndsWithSilentInputRequest()
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var mdaCatalog = new FixedFormsCatalogDataClient(CreateOneFieldDefinitions());
        var mdaFormContracts = new FixedMdaFormContractDataClient(CreateInputModeContract(InputModes.Voice, InputModes.Keyboard));
        var telemetryLogger = new StructuredCapturingLogger<EvaluationTelemetry>();
        var telemetry = new RecordingEvaluationTelemetry(CreateTelemetry(
            telemetryLogger));

        await EnqueueUtterancesAsync(speechClient, 4);
        speechClient.EnqueueTranscript("befehl tastatureingabe");

        var dialog = CreateDialog(messageBus, speechClient, tts, mdaCatalog, mdaFormContracts, telemetry);

        var result = await dialog.ExecuteAsync(
            "de",
            "one-field",
            formId: null,
            SpeechAssistantApplicationSessionState.Empty,
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
            CancellationToken.None);

        Assert.False(result.WasSubmitted, $"Prompts={string.Join(" || ", tts.Calls.Select(call => call.Text))}");
        Assert.True(
            result.IsSilentInputRequested,
            $"Prompts={string.Join(" || ", tts.Calls.Select(call => call.Text))}");
        Assert.Equal("name", result.SilentInputEligibility?.FieldId);

        Assert.DoesNotContain(
            tts.Calls,
            call => call.Text.StartsWith("Für dieses Feld ist Spracheingabe deaktiviert.", StringComparison.Ordinal));
        Assert.DoesNotContain(tts.Calls, call => call.Text.Contains("nicht verfügbar", StringComparison.Ordinal));
    }


    // Nach abgelehnter Vorlesezustimmung darf der Wert weder in den angeforderten Ansagen noch in den hier aufgezeichneten Telemetrie- und Protokollargumenten erscheinen.
    [Fact]
    public async Task ExecuteAsync_WhenSensitiveReadbackDeclined_MasksValueAndNeverLeaksToTelemetryOrLogs()
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var mdaCatalog = new FixedFormsCatalogDataClient(CreateOneFieldDefinitions());
        var mdaFormContracts = new FixedMdaFormContractDataClient(CreateReadbackOptInContract());
        var telemetryLogger = new StructuredCapturingLogger<EvaluationTelemetry>();
        var telemetry = new RecordingEvaluationTelemetry(CreateTelemetry(
            telemetryLogger));

        await EnqueueUtterancesAsync(speechClient, 4);
        speechClient.EnqueueTranscript(SensitiveSentinel);
        speechClient.EnqueueTranscript("nein");
        speechClient.EnqueueTranscript("übernehmen");
        speechClient.EnqueueTranscript("absenden");

        var dialog = CreateDialog(messageBus, speechClient, tts, mdaCatalog, mdaFormContracts, telemetry);

        var result = await dialog.ExecuteAsync(
            "de",
            "one-field",
            formId: null,
            SpeechAssistantApplicationSessionState.Empty,
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
            CancellationToken.None);

        Assert.True(result.WasSubmitted);
        var storedValue = result.ValuesByVariableId["secret"];
        Assert.False(string.IsNullOrWhiteSpace(storedValue));

        Assert.DoesNotContain(tts.Calls, call => ContainsSensitive(call.Text, storedValue));

        AssertSensitiveAbsentFromForbiddenSinks(telemetry, telemetryLogger, storedValue);
    }

    // Ausdrückliche Vorlesezustimmung erlaubt den Wert im TTS-Aufruf. Die hier erfassten Telemetrie- und Protokollargumente müssen weiterhin ohne ihn bleiben.
    [Fact]
    public async Task ExecuteAsync_WhenSensitiveReadbackOptedIn_SpeaksValueButNeverLeaksToTelemetryOrLogs()
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var mdaCatalog = new FixedFormsCatalogDataClient(CreateOneFieldDefinitions());
        var mdaFormContracts = new FixedMdaFormContractDataClient(CreateReadbackOptInContract());
        var telemetryLogger = new StructuredCapturingLogger<EvaluationTelemetry>();
        var telemetry = new RecordingEvaluationTelemetry(CreateTelemetry(
            telemetryLogger));

        await EnqueueUtterancesAsync(speechClient, 4);
        speechClient.EnqueueTranscript(SensitiveSentinel);
        speechClient.EnqueueTranscript("ja");
        speechClient.EnqueueTranscript("übernehmen");
        speechClient.EnqueueTranscript("absenden");

        var dialog = CreateDialog(messageBus, speechClient, tts, mdaCatalog, mdaFormContracts, telemetry);

        var result = await dialog.ExecuteAsync(
            "de",
            "one-field",
            formId: null,
            SpeechAssistantApplicationSessionState.Empty,
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
            CancellationToken.None);

        Assert.True(result.WasSubmitted);
        var storedValue = result.ValuesByVariableId["secret"];
        Assert.False(string.IsNullOrWhiteSpace(storedValue));

        Assert.Contains(tts.Calls, call => ContainsSensitive(call.Text, storedValue));

        AssertSensitiveAbsentFromForbiddenSinks(telemetry, telemetryLogger, storedValue);
    }

    // Die injizierte Uhr bleibt stehen: Beide Abbruchkommandos liegen damit im selben Fünfsekundenfenster. Nach abgelehnter erster Bestätigung muss der zweite Versuch gesperrt bleiben.
    [Fact]
    public async Task ExecuteAsync_WhenCancelTriggeredTwiceWithinRefractory_BlocksSecondAndRecordsSingleResolution()
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var mdaCatalog = new FixedFormsCatalogDataClient(
            CreateCatalogWithSettings(new VoiceDialogSettings { CancelRefractoryMs = 5000 }, CreateOneFieldApplication()));
        var mdaFormContracts = new FixedMdaFormContractDataClient(CreateOneFieldContract());
        var telemetryLogger = new StructuredCapturingLogger<EvaluationTelemetry>();
        var clock = new MutableClock(new DateTimeOffset(2026, 2, 8, 21, 0, 0, TimeSpan.Zero));
        var telemetry = new RecordingEvaluationTelemetry(CreateTelemetry(
            telemetryLogger));

        await EnqueueUtterancesAsync(speechClient, 6);
        speechClient.EnqueueTranscript("befehl abbrechen");
        speechClient.EnqueueTranscript("nein");
        speechClient.EnqueueTranscript("befehl abbrechen");
        speechClient.EnqueueTranscript("Max");
        speechClient.EnqueueTranscript("übernehmen");
        speechClient.EnqueueTranscript("absenden");

        var dialog = CreateDialog(messageBus, speechClient, tts, mdaCatalog, mdaFormContracts, telemetry, clock);

        var result = await dialog.ExecuteAsync(
            "de",
            "one-field",
            formId: null,
            SpeechAssistantApplicationSessionState.Empty,
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
            CancellationToken.None);

        Assert.True(result.WasSubmitted);
        Assert.Equal("Max", result.ValuesByVariableId["name"]);

        Assert.Single(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackDestructiveCommandResolved)
                && call.StringArguments.SequenceEqual([GlobalCommandIds.Cancel, bool.FalseString, bool.FalseString]));

        Assert.Single(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackDestructiveCommandResolved)
                && call.StringArguments.SequenceEqual([GlobalCommandIds.Cancel, bool.FalseString, bool.TrueString]));

        Assert.DoesNotContain(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackDestructiveCommandResolved)
                && call.StringArguments.SequenceEqual([GlobalCommandIds.Cancel, bool.TrueString, bool.FalseString]));
    }

    private static bool ContainsSensitive(string text, string storedValue)
        => text.Contains(SensitiveSentinel, StringComparison.OrdinalIgnoreCase)
            || text.Contains(storedValue, StringComparison.Ordinal);

    private static void AssertSensitiveAbsentFromForbiddenSinks(
        RecordingEvaluationTelemetry telemetry,
        StructuredCapturingLogger<EvaluationTelemetry> telemetryLogger,
        string storedValue)
    {
        // Prüft alle aufgezeichneten Stringargumente der Telemetrie auf den sensiblen Wert.
        Assert.DoesNotContain(telemetry.StringArguments, argument => ContainsSensitive(argument, storedValue));

        // Prüft außerdem die Stringdarstellung jedes Werts der strukturierten Studienprotokolle, einschließlich der JSON-Nutzlast.
        var logFragments = telemetryLogger.Entries
            .SelectMany(entry => entry.Values.Values.Select(value => value?.ToString() ?? string.Empty))
            .ToArray();
        Assert.DoesNotContain(logFragments, fragment => ContainsSensitive(fragment, storedValue));
    }

    private static FormContract CreateReadbackOptInContract()
    {
        return new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "one-field",
            FormId = FormId.From("one-field"),
            DisplayName = new LocalizedText { ["de"] = "Ein Feld" },
            SupportedLanguages = ["de"],
            EntryFieldGroupId = FieldGroupId.From("main"),
            StrictLocalization = true,
            Variables =
            [
                new VariableDefinition
                {
                    VariableId = VariableId.From("secret"),
                    Name = "secret",
                    ValueType = CreateValueType("string"),
                    PrivacyClass = PrivacyClass.Sensitive,
                    SensitiveDataPolicy = new SensitiveDataPolicy
                    {
                        VoiceInputPolicy = SensitiveDataPolicyDefaults.VoiceInputRecommended,
                        ReadbackPolicy = SensitiveDataPolicyDefaults.ReadbackOptInRequired
                    }
                }
            ],
            Fields =
            [
                new FieldDefinition
                {
                    FieldId = FieldId.From("secret"),
                    VariableId = VariableId.From("secret"),
                    Label = new LocalizedText { ["de"] = "Geheim" },
                    Editability = FieldEditability.UserEditable
                }
            ],
            FieldGroups =
            [
                new FieldGroupDefinition
                {
                    FieldGroupId = FieldGroupId.From("main"),
                    Title = new LocalizedText { ["de"] = "Main" },
                    Members = [new FieldGroupMember { Kind = "field", FieldId = FieldId.From("secret") }]
                }
            ]
        };
    }
}

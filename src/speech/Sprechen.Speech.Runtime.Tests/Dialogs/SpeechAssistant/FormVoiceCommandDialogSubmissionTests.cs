using System.Collections.Immutable;
using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogCatalogFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogSessionFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogTelemetryExpectations;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogTelemetryFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandSingleFieldContracts;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.ShortFormDialogTestData;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandDialogTestCollection))]
public sealed class FormVoiceCommandDialogSubmissionTests
{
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
        speechClient.Queue.EnqueueTranscript("Max");
        speechClient.Queue.EnqueueTranscript("übernehmen");
        speechClient.Queue.EnqueueTranscript("Mustermann");
        speechClient.Queue.EnqueueTranscript("übernehmen");
        speechClient.Queue.EnqueueTranscript("max@example.com");
        speechClient.Queue.EnqueueTranscript("übernehmen");
        speechClient.Queue.EnqueueTranscript("max@example.com");
        speechClient.Queue.EnqueueTranscript("übernehmen");
        speechClient.Queue.EnqueueTranscript("absenden");

        var dialog = CreateDialog(
            messageBus.Signals,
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
        speechClient.Queue.EnqueueTranscript("Max");
        speechClient.Queue.EnqueueTranscript("übernehmen");
        speechClient.Queue.EnqueueTranscript("zusammenfassung");
        speechClient.Queue.EnqueueTranscript("absenden");

        var dialog = CreateDialog(
            messageBus.Signals,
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
}

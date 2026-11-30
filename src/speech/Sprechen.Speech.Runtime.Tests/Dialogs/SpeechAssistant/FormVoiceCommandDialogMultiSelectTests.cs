using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogExecutionFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandMultiSelectContracts;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandDialogTestCollection))]
public sealed class FormVoiceCommandDialogMultiSelectTests
{
    [Fact]
    public async Task ExecuteAsync_WhenMultiSelectFirstTurnNamesOptionsAndDoneInOneBreath_SelectsBothAndCompletesWithoutASecondConfirmation()
    {
        // Zwei Optionen und fertig in einer Äußerung müssen direkt zur kanonischen Auswahl führen. fertig bestätigt die Auswahl bereits; eine zusätzliche generische Wertbestätigung entfällt.
        var (result, tts, telemetry) = await RunRequiredContactChannelsAsync(
            recordingCount: 5,
            ("E-mail, sms, fertig.", 86));

        AssertSubmittedSelection(result, "contactChannels", "email|sms");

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
        var (result, tts, _) = await RunMultiSelectToSubmissionAsync(
            CreateOptionalNewsletterTopicsContract(),
            recordingCount: 5,
            ("Fertig", 97),
            ("ja", 90));

        AssertSubmittedSelection(result, "newsletterTopics", string.Empty);

        Assert.Contains(tts.Calls, call => call.Text.Contains("keine", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task ExecuteAsync_WhenMandatoryMultiSelectDoneOnEmpty_RefusesAndCompletesOnlyAfterASelection()
    {
        // Bei minSelected 1 darf fertig ohne Auswahl nicht genügen; erst nach einer tatsächlich genannten Option kann das Feld enden.
        var (result, tts, _) = await RunRequiredContactChannelsAsync(
            recordingCount: 7,
            ("Fertig", 96),
            ("E-Mail", 88),
            ("fertig", 95),
            ("absenden", null),
            ("ja", 90));

        AssertSubmittedSelection(result, "contactChannels", "email");
        Assert.Contains(tts.Calls, call => call.Text.Contains("Noch nichts gewählt", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ExecuteAsync_WhenMultiSelectNamesOptionsThenAccepts_SelectionConfirmNamesBothAndUebernehmenCommitsOnce()
    {
        // Ohne Abschlusswort fragt die gemeinsame Auswahlbestätigung nach und nennt beide Optionen. Einmal übernehmen genügt; Absenden bleibt eine eigene Aktion.
        var (result, tts, _) = await RunRequiredContactChannelsAsync(
            recordingCount: 8,
            ("E-Mail, SMS", 90),
            ("übernehmen", 95));

        AssertSubmittedSelection(result, "contactChannels", "email|sms");

        Assert.Contains(tts.Calls, call => call.Text.Contains("E-Mail, SMS", StringComparison.Ordinal)
            && call.Text.Contains("Übernehmen", StringComparison.Ordinal));
        Assert.DoesNotContain(tts.Calls, call => call.Text.Contains("Übernehmen oder ändern", StringComparison.Ordinal));
        Assert.DoesNotContain(tts.Calls, call => call.Text.Contains("email|sms", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ExecuteAsync_WhenMultiSelectExtendedAtConfirmTurn_ReConfirmsBothThenAcceptCommits()
    {
        // Eine weitere Option an der Bestätigungsfrage erweitert die Menge und muss in der erneuten Bestätigung zusammen mit der bisherigen Auswahl erscheinen.
        var (result, tts, _) = await RunRequiredContactChannelsAsync(
            recordingCount: 8,
            ("E-Mail", 88),
            ("SMS", 90),
            ("übernehmen", 95));

        AssertSubmittedSelection(result, "contactChannels", "email|sms");
        Assert.Contains(tts.Calls, call => call.Text.Contains("E-Mail, SMS", StringComparison.Ordinal));
        Assert.DoesNotContain(tts.Calls, call => call.Text.Contains("Übernehmen oder ändern", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ExecuteAsync_WhenMultiSelectFinalizedWithDoneSynonym_StillCommitsAndSkipsTheGenericConfirmation()
    {
        // fertig bestätigt die Auswahl auch in einer eigenen späteren Äußerung. Danach ist keine generische Bestätigung nötig; absenden beendet das Formular.
        var (result, tts, _) = await RunRequiredContactChannelsAsync(
            recordingCount: 8,
            ("E-Mail", 88),
            ("fertig", 95));

        AssertSubmittedSelection(result, "contactChannels", "email");
        Assert.DoesNotContain(tts.Calls, call => call.Text.Contains("Übernehmen oder ändern", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ExecuteAsync_WhenMultiSelectFinalizedInlineAndAnotherFieldFollows_CommitAcknowledgmentNamesTheCommittedItems()
    {
        // Wenn nach der Auswahl ein weiteres Feld folgt, muss die Übernahmerückmeldung beide tatsächlich übernommenen Optionen benennen.
        var (result, tts, _) = await RunContactChannelsWithSecondFieldAsync(
            ("E-mail, sms, fertig.", 86));

        AssertSubmittedSelection(result, "contactChannels", "email|sms");

        Assert.Contains(
            tts.Calls,
            call => call.Text.Contains("E-Mail, SMS", StringComparison.Ordinal)
                && call.Text.Contains("wurde übernommen", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ExecuteAsync_WhenMultiSelectFinalizedPausedAndAnotherFieldFollows_CommitAcknowledgmentNamesTheCommittedItem()
    {
        // Auch ein getrennt gesprochenes fertig muss eine Rückmeldung mit dem übernommenen Wert erzeugen. wurde übernommen unterscheidet sie von der vorherigen Einladung Übernehmen.
        var (result, tts, _) = await RunContactChannelsWithSecondFieldAsync(
            ("E-Mail", 88),
            ("fertig", 95));

        AssertSubmittedSelection(result, "contactChannels", "email");

        Assert.Contains(
            tts.Calls,
            call => call.Text.Contains("wurde übernommen", StringComparison.Ordinal)
                && call.Text.Contains("E-Mail", StringComparison.Ordinal));
    }

    private static Task<(VoiceCommandDialogResult Result, RecordingTextToSpeechPlayer TextToSpeech, RecordingEvaluationTelemetry Telemetry)>
        RunRequiredContactChannelsAsync(
            int recordingCount,
            params (string Text, int? ConfidencePercent)[] selectionTurns)
        => RunMultiSelectToSubmissionAsync(CreateRequiredContactChannelsContract(), recordingCount, selectionTurns);

    private static Task<(VoiceCommandDialogResult Result, RecordingTextToSpeechPlayer TextToSpeech, RecordingEvaluationTelemetry Telemetry)>
        RunContactChannelsWithSecondFieldAsync(params (string Text, int? ConfidencePercent)[] firstFieldTurns)
        => RunMultiSelectToSubmissionAsync(
            CreateRequiredContactChannelsWithSecondFieldContract(),
            recordingCount: 10,
            [.. firstFieldTurns, ("E-Mail, fertig.", 90)]);

    private static Task<(VoiceCommandDialogResult Result, RecordingTextToSpeechPlayer TextToSpeech, RecordingEvaluationTelemetry Telemetry)>
        RunMultiSelectToSubmissionAsync(
            FormContract contract,
            int recordingCount,
            params (string Text, int? ConfidencePercent)[] transcripts)
        => RunContractDialogWithTimeoutAsync(contract, "Multi-select", recordingCount, [.. transcripts, ("absenden", null)]);

    private static void AssertSubmittedSelection(VoiceCommandDialogResult result, string variableId, string expectedSelection)
    {
        Assert.True(result.WasSubmitted);
        Assert.Equal(expectedSelection, result.ValuesByVariableId[variableId]);
    }
}

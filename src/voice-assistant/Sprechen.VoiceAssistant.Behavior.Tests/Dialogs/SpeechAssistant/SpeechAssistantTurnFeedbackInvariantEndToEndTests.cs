using static Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant.SpeechAssistantEndToEndFixture;
using static Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant.SpeechAssistantTurnFeedbackTestSetup;

namespace Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft Ausgabeaufrufe und Fortsetzung ausgewählter Katalog- und Formularauswahldialoge nach Rückfragen, Abbrüchen und Fehlern.
/// Der produktive Auswahldialog läuft mit Testdiensten; der anschließende Formularbefehlsdialog ist durch EchoVoiceCommandDialog ersetzt.
/// </summary>
[Collection(SpeechAssistantEndToEndTestCollection.Name)]
public sealed class SpeechAssistantTurnFeedbackInvariantEndToEndTests
{
    private const string AppName = SpeechAssistantPostWakeTestCatalog.AppName;
    private const string FormCancelledText = "Formularauswahl abgebrochen.";
    private const string LanguageKeptFragment = "Die Sprache bleibt";
    // Die Sprachwechselbestätigung verwendet die Zielsprache, damit sie auch ohne Verständnis der bisherigen Sitzungssprache beantwortet werden kann.
    private const string LanguageConfirmationFragment = "Switch the language to";
    // Ein Erkennungsfehler soll als technischer Fehler beschrieben werden und nicht als unverständliche Äußerung der Person.
    private const string RecoverableFailureFragment = "Die Spracherkennung ist derzeit nicht verfügbar";
    private const string EnglishAnnounceFragment = "There is one application";

    private static readonly TimeSpan EndToEndTimeout = TimeSpan.FromSeconds(10);

    private readonly SpeechAssistantTurnFeedbackTestSetup setup = new();

    // EchoVoiceCommandDialog ersetzt den Formularbefehlsdialog; dessen Bestätigungs-, Eskalations- und Zifferneingaben laufen hier nicht.

    [Fact]
    public async Task SelectionDialog_UnhandledIntent_SpeaksReListenPromptBeforeNextRound()
    {
        await using var assistant = await setup.StartCatalogAssistantAsync(
            6,
            ("Okay", null), // Aktivierung ohne angehängten Befehl.
            ("ja", null), // Ja ohne ausstehende Bestätigung.
            (AppName, 95),
            ("fertig", null)); // Der gestartete Testdialog gibt diese Eingabe zurück.

        await setup.AssertSpokenFeedbackAfterAsync(
            $"Es gibt eine Anwendung: {AppName}", UnrecognizedPromptText, EndToEndTimeout, "unhandled catalog intent");

        await setup.WaitForSpokenFragmentAsync("fertig", EndToEndTimeout);
        var calls = setup.TextToSpeechPlayer.Calls.Select(call => call.Text).ToArray();
        var unrecognizedIndex = Array.FindIndex(calls, text => text.Contains(UnrecognizedPromptText, StringComparison.Ordinal));
        var launchIndex = Array.FindIndex(calls, text => text.Contains($"Starte {AppName}", StringComparison.Ordinal));
        Assert.True(unrecognizedIndex >= 0, "Expected a spoken re-listen prompt for the unhandled intent.");
        Assert.True(launchIndex > unrecognizedIndex, "Expected the dialog to keep listening and launch after the spoken re-prompt.");
    }

    [Fact]
    public async Task LanguageChange_Declined_KeepsLanguageAudiblyAndContinues()
    {
        await using var assistant = await setup.StartCatalogAssistantAsync(
            7,
            ("Okay", null),
            ("sprache wechseln englisch", null),
            ("nein", null),
            (AppName, 95),
            ("fertig", null));

        await setup.AssertSpokenFeedbackAfterAsync(
            LanguageConfirmationFragment, LanguageKeptFragment, EndToEndTimeout, "declined language change");

        await setup.WaitForSpokenFragmentAsync("fertig", EndToEndTimeout);
        Assert.Equal("de", setup.Harness.UserLanguageState.SelectedIsoCode);
        Assert.Contains(setup.TextToSpeechPlayer.Calls, call => call.Text.Contains(LanguageKeptFragment, StringComparison.Ordinal));
    }

    [Fact]
    public async Task LanguageChange_Cancel_ExitsSelectionDialogAudibly()
    {
        await using var assistant = await setup.StartCatalogAssistantAsync(
            6,
            ("Okay", null),
            ("sprache wechseln englisch", null),
            ("abbrechen", null)); // Während der Sprachwechselbestätigung abbrechen.

        await setup.AssertSpokenFeedbackAfterAsync(
            LanguageConfirmationFragment, AppCancelledText, EndToEndTimeout, "cancelled language change");

        Assert.Equal("de", setup.Harness.UserLanguageState.SelectedIsoCode);
        Assert.Contains(setup.TextToSpeechPlayer.Calls, call => call.Text.Contains(AppCancelledText, StringComparison.Ordinal));
    }

    [Fact]
    public async Task FormSelectionConfirmingPhase_Cancel_ExitsDialogAudibly()
    {
        await setup.Harness.EnqueueSessionEntryAndUtterancesAsync(
            6,
            ("Okay bitte Anwendungskatalog oeffnen", null),
            ("eins", null), // Erstes Formular auswählen.
            ("abbrechen", null)); // Während der Formularbestätigung abbrechen.

        var context = setup.CreateFormSelectionContext(
            "test-app",
            ("form1", "Form Eins"),
            ("form2", "Form Zwei"));
        await using var assistant = await StartAssistantAsync(context);

        await setup.AssertSpokenFeedbackAfterAsync(
            "Ist das richtig", FormCancelledText, EndToEndTimeout, "cancel in confirming phase");

        Assert.Contains(setup.TextToSpeechPlayer.Calls, call => call.Text.Contains("Form Eins", StringComparison.Ordinal) && call.Text.Contains("Ist das richtig", StringComparison.Ordinal));
        Assert.Contains(setup.TextToSpeechPlayer.Calls, call => call.Text.Contains(FormCancelledText, StringComparison.Ordinal));
    }

    [Fact]
    public async Task RecoverableCaptureFailure_SpeaksDistinctCueAndStillCompletes()
    {
        var context = setup.CreateCatalogContext();

        await setup.Harness.EnqueueSessionEntryAndUtterancesAsync(6);
        var harness = setup.Harness;
        harness.SpeechInputClient.Queue.EnqueueTranscript("Okay");
        // Drei aufeinanderfolgende Erkennungsfehler sollen die Wiederholungen des Erkennungsdienstes ausschöpfen und eine Fehlermeldung im Dialog auslösen.
        // Danach folgt ein gültiges Transkript, damit die Fortsetzung geprüft werden kann.
        harness.SpeechInputClient.Queue.EnqueueSpeechToTextException(new InvalidOperationException("stt-fault"));
        harness.SpeechInputClient.Queue.EnqueueSpeechToTextException(new InvalidOperationException("stt-fault"));
        harness.SpeechInputClient.Queue.EnqueueSpeechToTextException(new InvalidOperationException("stt-fault"));
        harness.SpeechInputClient.Queue.EnqueueTranscript(AppName, confidencePercent: 95); // Nach dem Fehler die Anwendung auswählen.
        harness.SpeechInputClient.Queue.EnqueueTranscript("fertig");

        await using var assistant = await StartAssistantAsync(context);

        await setup.AssertSpokenFeedbackAfterAsync(
            $"Es gibt eine Anwendung: {AppName}", RecoverableFailureFragment, EndToEndTimeout, "recoverable capture failure");

        // Die nachfolgende Testeingabe muss weiterhin ausgegeben werden.
        await setup.WaitForSpokenFragmentAsync("fertig", EndToEndTimeout);
        Assert.Contains(setup.TextToSpeechPlayer.Calls, call => call.Text.Contains(RecoverableFailureFragment, StringComparison.Ordinal));
    }

    [Fact]
    public async Task ConfirmedLanguageChange_RestartStage_SuccessorAnnouncesInNewLanguage()
    {
        await using var assistant = await setup.StartCatalogAssistantAsync(
            7,
            ("Okay", null),
            ("sprache wechseln englisch", null),
            ("ja", null),
            ("one", 95), // Im neu gestarteten englischen Dialog auswählen.
            ("done", null));

        // Nach dem Neustart muss der Folgedialog seine Ankündigung in der neuen Sprache erzeugen.
        await setup.AssertSpokenFeedbackAfterAsync(
            LanguageConfirmationFragment, EnglishAnnounceFragment, EndToEndTimeout, "restart-requested stage");

        await setup.WaitForSpokenFragmentAsync("done", EndToEndTimeout);
        Assert.Equal("en", setup.Harness.UserLanguageState.SelectedIsoCode);
        Assert.Contains(setup.TextToSpeechPlayer.Calls, call => call.Text.Contains(EnglishAnnounceFragment, StringComparison.Ordinal) && call.LanguageCode == "en");
    }

    [Fact]
    public async Task SelectionLaunchStage_SuccessorVoiceCommandSpeaks()
    {
        await using var assistant = await setup.StartCatalogAssistantAsync(
            5,
            ("Okay", null),
            (AppName, 95),
            ("fertig", null));

        // Nach der Startmeldung des Auswahldialogs muss der anschließende Testdialog eine Ausgabe erzeugen.
        await setup.AssertSpokenFeedbackAfterAsync(
            $"Starte {AppName}", "fertig", EndToEndTimeout, "launch hand-off stage");

        Assert.Contains(setup.TextToSpeechPlayer.Calls, call => call.Text == "fertig");
    }
}

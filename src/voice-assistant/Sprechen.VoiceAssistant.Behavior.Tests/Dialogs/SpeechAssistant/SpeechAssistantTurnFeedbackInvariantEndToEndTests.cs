using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Identifiers;
using Sprechen.VoiceAssistant.Behavior.Tests.TestDoubles;

namespace Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft Ausgabeaufrufe und Fortsetzung ausgewählter Katalog- und Formularauswahldialoge nach Rückfragen, Abbrüchen und Fehlern.
/// Der produktive Auswahldialog läuft mit Testdiensten; der anschließende Formularbefehlsdialog ist durch EchoVoiceCommandDialog ersetzt.
/// </summary>
[Collection(SpeechAssistantEndToEndTestCollection.Name)]
public sealed class SpeechAssistantTurnFeedbackInvariantEndToEndTests
{
    private const string AppName = "Beispiel";
    private const string UnrecognizedPromptText = "Das habe ich nicht verstanden. Bitte noch einmal.";
    private const string AppCancelledText = "Anwendungsauswahl abgebrochen.";
    private const string FormCancelledText = "Formularauswahl abgebrochen.";
    private const string LanguageKeptFragment = "Die Sprache bleibt";
    // Die Sprachwechselbestätigung verwendet die Zielsprache, damit sie auch ohne Verständnis der bisherigen Sitzungssprache beantwortet werden kann.
    private const string LanguageConfirmationFragment = "Switch the language to";
    // Ein Erkennungsfehler soll als technischer Fehler beschrieben werden und nicht als unverständliche Äußerung der Person.
    private const string RecoverableFailureFragment = "Die Spracherkennung ist derzeit nicht verfügbar";
    private const string EnglishAnnounceFragment = "There is one application";

    private static readonly TimeSpan EndToEndTimeout = TimeSpan.FromSeconds(10);

    // EchoVoiceCommandDialog ersetzt den Formularbefehlsdialog; dessen Bestätigungs-, Eskalations- und Zifferneingaben laufen hier nicht.

    [Fact]
    public async Task SelectionDialog_UnhandledIntent_SpeaksReListenPromptBeforeNextRound()
    {
        var fixture = new SpeechAssistantEndToEndFixture();
        var (harness, tts, readFeedback, context) = CreateCatalogHarness(fixture, ConfirmationPolicy.Never);

        await harness.EnqueueSessionEntryAndUtterancesAsync(6);
        harness.SpeechInputClient.Queue.EnqueueTranscript("Okay");   // Aktivierung ohne angehängten Befehl.
        harness.SpeechInputClient.Queue.EnqueueTranscript("ja");     // Ja ohne ausstehende Bestätigung.
        harness.SpeechInputClient.Queue.EnqueueTranscript(AppName, confidencePercent: 95);
        harness.SpeechInputClient.Queue.EnqueueTranscript("fertig"); // Der gestartete Testdialog gibt diese Eingabe zurück.

        await using var assistant = new SpeechAssistantService(context);

        await assistant.StartAsync(CancellationToken.None);

        await WaitForSpokenAsync(fixture, tts, $"Es gibt eine Anwendung: {AppName}");
        var cursor = fixture.GetFeedbackCursor(readFeedback);
        await WaitForSpokenAsync(fixture, tts, UnrecognizedPromptText);
        await fixture.AssertFeedbackProducedAfterAsync(readFeedback, cursor, EndToEndTimeout, "unhandled catalog intent");

        await WaitForSpokenAsync(fixture, tts, "fertig");
        var calls = tts.Calls.Select(call => call.Text).ToArray();
        var unrecognizedIndex = Array.FindIndex(calls, text => text.Contains(UnrecognizedPromptText, StringComparison.Ordinal));
        var launchIndex = Array.FindIndex(calls, text => text.Contains($"Starte {AppName}", StringComparison.Ordinal));
        Assert.True(unrecognizedIndex >= 0, "Expected a spoken re-listen prompt for the unhandled intent.");
        Assert.True(launchIndex > unrecognizedIndex, "Expected the dialog to keep listening and launch after the spoken re-prompt.");
    }

    [Fact]
    public async Task LanguageChange_Declined_KeepsLanguageAudiblyAndContinues()
    {
        var fixture = new SpeechAssistantEndToEndFixture();
        var (harness, tts, readFeedback, context) = CreateCatalogHarness(fixture, ConfirmationPolicy.Never);

        await harness.EnqueueSessionEntryAndUtterancesAsync(7);
        harness.SpeechInputClient.Queue.EnqueueTranscript("Okay");
        harness.SpeechInputClient.Queue.EnqueueTranscript("sprache wechseln englisch");
        harness.SpeechInputClient.Queue.EnqueueTranscript("nein");
        harness.SpeechInputClient.Queue.EnqueueTranscript(AppName, confidencePercent: 95);
        harness.SpeechInputClient.Queue.EnqueueTranscript("fertig");

        await using var assistant = new SpeechAssistantService(context);

        await assistant.StartAsync(CancellationToken.None);

        await WaitForSpokenAsync(fixture, tts, LanguageConfirmationFragment);
        var cursor = fixture.GetFeedbackCursor(readFeedback);
        await WaitForSpokenAsync(fixture, tts, LanguageKeptFragment);
        await fixture.AssertFeedbackProducedAfterAsync(readFeedback, cursor, EndToEndTimeout, "declined language change");

        await WaitForSpokenAsync(fixture, tts, "fertig");
        Assert.Equal("de", harness.UserLanguageState.SelectedIsoCode);
        Assert.Contains(tts.Calls, call => call.Text.Contains(LanguageKeptFragment, StringComparison.Ordinal));
    }

    [Fact]
    public async Task LanguageChange_Cancel_ExitsSelectionDialogAudibly()
    {
        var fixture = new SpeechAssistantEndToEndFixture();
        var (harness, tts, readFeedback, context) = CreateCatalogHarness(fixture, ConfirmationPolicy.Never);

        await harness.EnqueueSessionEntryAndUtterancesAsync(6);
        harness.SpeechInputClient.Queue.EnqueueTranscript("Okay");
        harness.SpeechInputClient.Queue.EnqueueTranscript("sprache wechseln englisch");
        harness.SpeechInputClient.Queue.EnqueueTranscript("abbrechen"); // Während der Sprachwechselbestätigung abbrechen.

        await using var assistant = new SpeechAssistantService(context);

        await assistant.StartAsync(CancellationToken.None);

        await WaitForSpokenAsync(fixture, tts, LanguageConfirmationFragment);
        var cursor = fixture.GetFeedbackCursor(readFeedback);
        await WaitForSpokenAsync(fixture, tts, AppCancelledText);
        await fixture.AssertFeedbackProducedAfterAsync(readFeedback, cursor, EndToEndTimeout, "cancelled language change");

        Assert.Equal("de", harness.UserLanguageState.SelectedIsoCode);
        Assert.Contains(tts.Calls, call => call.Text.Contains(AppCancelledText, StringComparison.Ordinal));
    }

    [Fact]
    public async Task FormSelectionConfirmingPhase_Cancel_ExitsDialogAudibly()
    {
        var fixture = new SpeechAssistantEndToEndFixture();
        var harness = new SpeechAssistantSelectionEndToEndHarness(fixture);
        var speechInputClient = harness.SpeechInputClient;
        var recorders = fixture.CreateFeedbackRecorders();
        var tts = recorders.TextToSpeechPlayer;

        await harness.EnqueueSessionEntryAndUtterancesAsync(6);
        speechInputClient.Queue.EnqueueTranscript("Okay bitte Anwendungskatalog oeffnen");
        speechInputClient.Queue.EnqueueTranscript("eins");      // Erstes Formular auswählen.
        speechInputClient.Queue.EnqueueTranscript("abbrechen"); // Während der Formularbestätigung abbrechen.

        var catalog = fixture.CreateMultiFormCatalog(
            "test-app",
            "de",
            new VoiceDialogSettings(),
            ("form1", "Form Eins"),
            ("form2", "Form Zwei"));
        var mdaCatalog = new FixedFormsCatalogDataClient(catalog);
        var formSelectionDialog = FormSelectionDialogTestFactory.Create(
            new FormSelectionDialogTestSpeech(
                harness.InteractionSignals,
                speechInputClient,
                tts),
            mdaCatalog,
            SpeechAssistantSelectionEndToEndHarness.CreateCatalogIntentParser(),
            new FormSelectionMatcher(),
            harness.UserLanguageState);

        var context = harness.CreateContext(
            tts,
            recorders.EarconPlayer,
            new FixedFormsCatalogDialog("test-app", "Test Application", 2, "form1"),
            formSelectionDialog);

        await using var assistant = new SpeechAssistantService(context);

        await assistant.StartAsync(CancellationToken.None);

        await WaitForSpokenAsync(fixture, tts, "Ist das richtig");
        var cursor = fixture.GetFeedbackCursor(recorders.ReadFeedback);
        await WaitForSpokenAsync(fixture, tts, FormCancelledText);
        await fixture.AssertFeedbackProducedAfterAsync(recorders.ReadFeedback, cursor, EndToEndTimeout, "cancel in confirming phase");

        Assert.Contains(tts.Calls, call => call.Text.Contains("Form Eins", StringComparison.Ordinal) && call.Text.Contains("Ist das richtig", StringComparison.Ordinal));
        Assert.Contains(tts.Calls, call => call.Text.Contains(FormCancelledText, StringComparison.Ordinal));
    }

    [Fact]
    public async Task RecoverableCaptureFailure_SpeaksDistinctCueAndStillCompletes()
    {
        var fixture = new SpeechAssistantEndToEndFixture();
        var (harness, tts, readFeedback, context) = CreateCatalogHarness(fixture, ConfirmationPolicy.Never);

        await harness.EnqueueSessionEntryAndUtterancesAsync(6);
        harness.SpeechInputClient.Queue.EnqueueTranscript("Okay");
        // Drei aufeinanderfolgende Erkennungsfehler sollen die Wiederholungen des Erkennungsdienstes ausschöpfen und eine Fehlermeldung im Dialog auslösen.
        // Danach folgt ein gültiges Transkript, damit die Fortsetzung geprüft werden kann.
        harness.SpeechInputClient.Queue.EnqueueSpeechToTextException(new InvalidOperationException("stt-fault"));
        harness.SpeechInputClient.Queue.EnqueueSpeechToTextException(new InvalidOperationException("stt-fault"));
        harness.SpeechInputClient.Queue.EnqueueSpeechToTextException(new InvalidOperationException("stt-fault"));
        harness.SpeechInputClient.Queue.EnqueueTranscript(AppName, confidencePercent: 95); // Nach dem Fehler die Anwendung auswählen.
        harness.SpeechInputClient.Queue.EnqueueTranscript("fertig");

        await using var assistant = new SpeechAssistantService(context);

        await assistant.StartAsync(CancellationToken.None);

        await WaitForSpokenAsync(fixture, tts, $"Es gibt eine Anwendung: {AppName}");
        var cursor = fixture.GetFeedbackCursor(readFeedback);
        await WaitForSpokenAsync(fixture, tts, RecoverableFailureFragment);
        await fixture.AssertFeedbackProducedAfterAsync(readFeedback, cursor, EndToEndTimeout, "recoverable capture failure");

        // Die nachfolgende Testeingabe muss weiterhin ausgegeben werden.
        await WaitForSpokenAsync(fixture, tts, "fertig");
        Assert.Contains(tts.Calls, call => call.Text.Contains(RecoverableFailureFragment, StringComparison.Ordinal));
    }

    [Fact]
    public async Task ConfirmedLanguageChange_RestartStage_SuccessorAnnouncesInNewLanguage()
    {
        var fixture = new SpeechAssistantEndToEndFixture();
        var (harness, tts, readFeedback, context) = CreateCatalogHarness(fixture, ConfirmationPolicy.Never);

        await harness.EnqueueSessionEntryAndUtterancesAsync(7);
        harness.SpeechInputClient.Queue.EnqueueTranscript("Okay");
        harness.SpeechInputClient.Queue.EnqueueTranscript("sprache wechseln englisch");
        harness.SpeechInputClient.Queue.EnqueueTranscript("ja");
        harness.SpeechInputClient.Queue.EnqueueTranscript("one", confidencePercent: 95); // Im neu gestarteten englischen Dialog auswählen.
        harness.SpeechInputClient.Queue.EnqueueTranscript("done");

        await using var assistant = new SpeechAssistantService(context);

        await assistant.StartAsync(CancellationToken.None);

        await WaitForSpokenAsync(fixture, tts, LanguageConfirmationFragment);
        var cursor = fixture.GetFeedbackCursor(readFeedback);
        // Nach dem Neustart muss der Folgedialog seine Ankündigung in der neuen Sprache erzeugen.
        await WaitForSpokenAsync(fixture, tts, EnglishAnnounceFragment);
        await fixture.AssertFeedbackProducedAfterAsync(readFeedback, cursor, EndToEndTimeout, "restart-requested stage");

        await WaitForSpokenAsync(fixture, tts, "done");
        Assert.Equal("en", harness.UserLanguageState.SelectedIsoCode);
        Assert.Contains(tts.Calls, call => call.Text.Contains(EnglishAnnounceFragment, StringComparison.Ordinal) && call.LanguageCode == "en");
    }

    [Fact]
    public async Task SelectionLaunchStage_SuccessorVoiceCommandSpeaks()
    {
        var fixture = new SpeechAssistantEndToEndFixture();
        var (harness, tts, readFeedback, context) = CreateCatalogHarness(fixture, ConfirmationPolicy.Never);

        await harness.EnqueueSessionEntryAndUtterancesAsync(5);
        harness.SpeechInputClient.Queue.EnqueueTranscript("Okay");
        harness.SpeechInputClient.Queue.EnqueueTranscript(AppName, confidencePercent: 95);
        harness.SpeechInputClient.Queue.EnqueueTranscript("fertig");

        await using var assistant = new SpeechAssistantService(context);

        await assistant.StartAsync(CancellationToken.None);

        // Nach der Startmeldung des Auswahldialogs muss der anschließende Testdialog eine Ausgabe erzeugen.
        await WaitForSpokenAsync(fixture, tts, $"Starte {AppName}");
        var cursor = fixture.GetFeedbackCursor(readFeedback);
        await WaitForSpokenAsync(fixture, tts, "fertig");
        await fixture.AssertFeedbackProducedAfterAsync(readFeedback, cursor, EndToEndTimeout, "launch hand-off stage");

        Assert.Contains(tts.Calls, call => call.Text == "fertig");
    }

    private async Task WaitForSpokenAsync(SpeechAssistantEndToEndFixture fixture, RecordingTextToSpeechPlayer tts, string fragment)
    {
        try
        {
            await fixture.WaitUntilAsync(
                () => tts.Calls.Any(call => call.Text.Contains(fragment, StringComparison.Ordinal)),
                EndToEndTimeout);
        }
        catch (TimeoutException ex)
        {
            var spoken = string.Join(" | ", tts.Calls.Select(call => $"{call.LanguageCode}:{call.Text}"));
            throw new TimeoutException($"Expected spoken feedback containing '{fragment}'. Spoken=[{spoken}]", ex);
        }
    }

    private static (SpeechAssistantSelectionEndToEndHarness Harness, RecordingTextToSpeechPlayer Tts, Func<IReadOnlyList<string>> ReadFeedback, SpeechAssistantContext Context) CreateCatalogHarness(
        SpeechAssistantEndToEndFixture fixture,
        ConfirmationPolicy confirmationPolicy)
    {
        var harness = new SpeechAssistantSelectionEndToEndHarness(fixture);
        var recorders = fixture.CreateFeedbackRecorders();
        var catalog = CreateCatalog(new VoiceDialogSettings { ConfirmationPolicy = confirmationPolicy });
        var context = harness.CreateCatalogContext(catalog, recorders.TextToSpeechPlayer, recorders.EarconPlayer);

        return (harness, recorders.TextToSpeechPlayer, recorders.ReadFeedback, context);
    }

    private static FormsCatalog CreateCatalog(VoiceDialogSettings settings)
    {
        return new FormsCatalog
        {
            SchemaVersion = "1",
            CatalogVersion = "1",
            VoiceDialogSettings = settings,
            SelectionDialog = CreateSelectionDialog(),
            Applications = [CreateApplication("beispiel.app", AppName)]
        };
    }

    private static ApplicationDescriptor CreateApplication(string id, string displayName)
    {
        return new ApplicationDescriptor
        {
            ApplicationId = id,
            DisplayName = new LocalizedText { ["de"] = displayName, ["en"] = displayName },
            Description = new LocalizedText { ["de"] = $"{displayName} Beschreibung", ["en"] = $"{displayName} description" },
            SupportedLanguages = ["de", "en"],
            DefaultLanguage = "de",
            Forms =
            [
                new FormDescriptor
                {
                    FormId = FormId.From("main-form"),
                    DisplayName = new LocalizedText { ["de"] = "Hauptformular", ["en"] = "Main form" },
                    Description = new LocalizedText { ["de"] = "Hauptformular", ["en"] = "Main form" },
                    LatestContractVersion = "1",
                    AvailableContractVersions = ["1"]
                }
            ]
        };
    }

    private static ApplicationSelectionDialog CreateSelectionDialog()
    {
        return SpeechAssistantSelectionEndToEndHarness.CreateSelectionDialog(
            new Dictionary<string, string>
            {
                [CatalogDialogPromptIds.AppAnnouncingSingle] = "Es gibt eine Anwendung: {{name}}. Sagen Sie den Namen oder Hilfe.",
                [CatalogDialogPromptIds.AppListIntro] = "Verfuegbare Anwendungen: {{count}}.",
                [CatalogDialogPromptIds.AppSearchResultsIntro] = "Gefunden: {{count}} Anwendungen fuer {{query}}.",
                [CatalogDialogPromptIds.AppHelp] = "Sagen Sie alle Anwendungen, Suche nach, Name, Nummer, wiederholen oder abbrechen.",
                [CatalogDialogPromptIds.AppCancelled] = AppCancelledText,
                [CatalogDialogPromptIds.AppChangeLanguage] = "Sagen Sie Sprache wechseln plus eine unterstuetzte Sprache.",
                [CatalogDialogPromptIds.AppNoApplications] = "Keine Anwendungen verfuegbar.",
                [CatalogDialogPromptIds.AppNoSearchResults] = "Keine Anwendungen fuer {{query}} gefunden.",
                [CatalogDialogPromptIds.AppInvalidNumber] = "Bitte waehlen Sie eine Zahl zwischen 1 und {{max}}.",
                [CatalogDialogPromptIds.AppNoDescription] = "Keine Beschreibung verfuegbar.",
            },
            "There is one application: {{name}}. Say the name or help.",
            "Say all applications, search for, name, number, repeat or cancel.",
            SpeechAssistantSelectionEndToEndHarness.CreatePrompt(
                CatalogDialogPromptIds.AppUnrecognized,
                UnrecognizedPromptText,
                "I did not understand. Please repeat."));
    }
}

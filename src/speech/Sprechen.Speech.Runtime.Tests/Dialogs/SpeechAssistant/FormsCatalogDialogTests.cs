using System.Security.Cryptography;
using System.Text;
using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using AppSpeechTranscript = Sprechen.Speech.App.Contracts.Services.SpeechTranscript;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormsCatalogDialogTestCatalog;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormsCatalogDialogTestEvidence;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormsCatalogDialogTests))]
public sealed class FormsCatalogDialogTests
{
    [Fact]
    public async Task ExecuteAsync_FiltersApplicationsByLanguage()
    {
        var fixture = new FormsCatalogDialogFixture<QueuedSpeechInputClient>(new());
        var speechClient = fixture.SpeechClient;
        var tts = fixture.Tts;
        var trace = new RecordingSpeechAssistantTrace();

        var catalog = CreateCatalog(
            new VoiceDialogSettings { ConfirmationPolicy = ConfirmationPolicy.Never },
            CreateApplication("app.de", "Deutsch App", supportedLanguages: ["de"]),
            CreateApplication("app.en", "English App", supportedLanguages: ["en"]));

        await SelectionDialogTestSpeech.EnqueueUtterancesAsync(speechClient, ("eins", 95));
        var dialog = fixture.CreateDialog(catalog, trace);

        var result = await dialog.ExecuteAsync("de", "application-selection", CancellationToken.None);

        Assert.False(result.WasCancelled);
        Assert.Equal("app.de", result.SelectedApplicationId);
        Assert.Equal(1, result.FormCount);

        Assert.Equal(1, speechClient.RecordCallCount);
        Assert.Equal(1, speechClient.SpeechToTextCallCount);

        var calls = tts.Calls.ToArray();
        Assert.Equal(2, calls.Length);
        Assert.Contains("Deutsch App", calls[0].Text);
        Assert.Contains("Deutsch App", calls[1].Text);
        var evidenceEntries = trace.Entries
            .Where(static entry => entry.Message.StartsWith("catalog-selection event=", StringComparison.Ordinal))
            .ToArray();
        Assert.Collection(
            evidenceEntries,
            entry => Assert.Equal(
                "catalog-selection event=prompt_scheduled promptId=selection.announce promptSha256=" +
                ComputePromptSha256(calls[0].Text),
                entry.Message),
            entry => Assert.Equal(
                "catalog-selection event=candidates_matched candidateIds=[app.de]",
                entry.Message),
            entry => Assert.Equal(
                "catalog-selection event=candidate_chosen candidateId=app.de",
                entry.Message),
            entry => Assert.Equal(
                "catalog-selection event=prompt_scheduled promptId=selection.launch candidateId=app.de promptSha256=" +
                ComputePromptSha256(calls[1].Text),
                entry.Message),
            entry => Assert.Equal(
                "catalog-selection event=selection_launch candidateId=app.de",
                entry.Message));
        Assert.All(evidenceEntries, entry => Assert.Equal("application-selection", entry.CorrelationId));
    }

    [Fact]
    public async Task ExecuteAsync_WhenListeningInputIsUnrecognized_SpeaksUnrecognizedPromptAndReListens()
    {
        var fixture = new FormsCatalogDialogFixture<QueuedSpeechInputClient>(new());
        var speechClient = fixture.SpeechClient;
        var tts = fixture.Tts;

        var catalog = CreateAlphaBetaCatalog(
            new VoiceDialogSettings { ConfirmationPolicy = ConfirmationPolicy.Never });

        await SelectionDialogTestSpeech.EnqueueUtterancesAsync(
            speechClient,
            ("ja", 95),
            ("eins", 95));
        var dialog = fixture.CreateDialog(catalog);

        var result = await dialog.ExecuteAsync("de", CancellationToken.None);

        Assert.False(result.WasCancelled);
        Assert.Equal("alpha", result.SelectedApplicationId);
        Assert.Equal(2, speechClient.RecordCallCount);
        Assert.Contains(
            tts.Calls,
            call => call.Text.Contains("Das habe ich nicht verstanden", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ExecuteAsync_SearchUsesTags_AndSelectionByNumberUsesFilteredResults()
    {
        var fixture = new FormsCatalogDialogFixture<QueuedSpeechInputClient>(new());
        var speechClient = fixture.SpeechClient;
        var tts = fixture.Tts;

        var catalog = CreateCatalog(
            new VoiceDialogSettings { ConfirmationPolicy = ConfirmationPolicy.Never },
            CreateApplication("alpha", "Alpha", supportedLanguages: ["de"], tags: ["other"]),
            CreateApplication("beta", "Beta", supportedLanguages: ["de"], tags: ["target"]));

        await SelectionDialogTestSpeech.EnqueueUtterancesAsync(
            speechClient,
            ("suche nach target", 95),
            ("zwei", 95));
        var dialog = fixture.CreateDialog(catalog);

        var result = await dialog.ExecuteAsync("de", CancellationToken.None);

        Assert.False(result.WasCancelled);
        Assert.Equal("beta", result.SelectedApplicationId);

        Assert.Equal(2, speechClient.RecordCallCount);
        Assert.Equal(2, speechClient.SpeechToTextCallCount);

        var calls = tts.Calls.ToArray();
        Assert.Equal(8, calls.Length);
        Assert.True(calls.Count(call => call.Text.Contains("Beta", StringComparison.Ordinal)) >= 3);
        Assert.Contains(
            calls,
            call => call.Text.Contains("Nummer 2", StringComparison.Ordinal)
                && call.Text.Contains("Beta", StringComparison.Ordinal));
        Assert.Contains("Beta", calls[^1].Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ExecuteAsync_WhenApplicationSearchHasNoResults_EvidenceHashesUserDerivedPromptWithoutLeakingQuery()
    {
        const string secretQuery = "privatcodeqzxv7391";
        var fixture = new FormsCatalogDialogFixture<QueuedSpeechInputClient>(new());
        var speechClient = fixture.SpeechClient;
        var tts = fixture.Tts;
        var trace = new RecordingSpeechAssistantTrace();
        var catalog = CreateAlphaBetaCatalog(
            new VoiceDialogSettings { ConfirmationPolicy = ConfirmationPolicy.Never });

        await SelectionDialogTestSpeech.EnqueueUtterancesAsync(
            speechClient,
            ($"suche nach {secretQuery}", 95),
            ("eins", 95));
        var dialog = fixture.CreateDialog(catalog, trace);

        var result = await dialog.ExecuteAsync(
            "de",
            "application-selection-privacy",
            CancellationToken.None);

        Assert.False(result.WasCancelled);
        Assert.Equal("alpha", result.SelectedApplicationId);
        var userDerivedPrompt = Assert.Single(
            tts.Calls,
            call => call.Text.Contains(secretQuery, StringComparison.Ordinal));
        var expectedDigest = ComputePromptSha256(userDerivedPrompt.Text);
        var evidenceEntries = trace.Entries
            .Where(static entry => entry.Message.StartsWith("catalog-selection event=", StringComparison.Ordinal))
            .ToArray();
        Assert.Contains(
            evidenceEntries,
            entry => entry.Message ==
                $"catalog-selection event=prompt_scheduled promptId=selection.listening promptSha256={expectedDigest}");
        Assert.All(trace.Entries, entry => Assert.DoesNotContain(secretQuery, entry.Message, StringComparison.Ordinal));
        Assert.All(
            evidenceEntries.Where(static entry => entry.Message.Contains("event=prompt_scheduled", StringComparison.Ordinal)),
            entry => Assert.DoesNotContain(" text=", entry.Message, StringComparison.Ordinal));
    }

    [Fact]
    public async Task ExecuteAsync_WhenUserSelectedInformalPoliteness_UsesInformalSystemPrompt()
    {
        var fixture = new FormsCatalogDialogFixture<QueuedSpeechInputClient>(new());
        var speechClient = fixture.SpeechClient;
        var tts = fixture.Tts;
        var userLanguageState = fixture.LanguageState;
        userLanguageState.SetSelectedPolitenessLevel(PolitenessLevel.Informal);

        var catalog = CreateAlphaBetaCatalog(
            new VoiceDialogSettings { ConfirmationPolicy = ConfirmationPolicy.Never });

        await SelectionDialogTestSpeech.EnqueueUtterancesAsync(speechClient, ("eins", 95));
        var dialog = fixture.CreateDialog(catalog);

        var result = await dialog.ExecuteAsync("de", CancellationToken.None);

        Assert.False(result.WasCancelled);
        var calls = tts.Calls.ToArray();
        Assert.True(calls.Length >= 4);
        var announcementText = string.Join(" ", calls.Take(4).Select(static call => call.Text));
        Assert.Contains("Alpha", announcementText, StringComparison.Ordinal);
        Assert.Contains("Beta", announcementText, StringComparison.Ordinal);
        Assert.Contains("Sag die Nummer oder den Namen", announcementText, StringComparison.Ordinal);
    }
}

[Collection(nameof(FormsCatalogDialogTests))]
public sealed class FormsCatalogDialogConfirmationTests
{
    [Fact]
    public async Task ExecuteAsync_WhenConfirmationPolicyAlways_SelectByNumber_RequiresConfirmation()
    {
        var fixture = new FormsCatalogDialogFixture<QueuedSpeechInputClient>(new());
        var speechClient = fixture.SpeechClient;
        var tts = fixture.Tts;

        var catalog = CreateAlphaBetaCatalog(
            new VoiceDialogSettings { ConfirmationPolicy = ConfirmationPolicy.Always });

        await SelectionDialogTestSpeech.EnqueueUtterancesAsync(
            speechClient,
            ("eins", 95),
            ("ja", 95));
        var dialog = fixture.CreateDialog(catalog);

        var result = await dialog.ExecuteAsync("de", CancellationToken.None);

        Assert.False(result.WasCancelled);
        Assert.Equal("alpha", result.SelectedApplicationId);
        Assert.Equal(2, speechClient.RecordCallCount);
        Assert.Equal(2, speechClient.SpeechToTextCallCount);

        var calls = tts.Calls.ToArray();
        Assert.Equal(6, calls.Length);
        Assert.Contains("Alpha", calls[^2].Text, StringComparison.Ordinal);
        Assert.Contains("Ist das richtig", calls[^2].Text, StringComparison.Ordinal);
        Assert.Contains("Alpha", calls[^1].Text, StringComparison.Ordinal);
    }

    // Der genaue Anwendungsname bei Konfidenz 63 verlangt in allen fünf Sprachen die normale Bestätigung; eine Zustimmung wählt das einfache Beispiel.
    // Beide Beispiele teilen ein Wort im Namen. Die vollständige lokalisierte Bezeichnung
    // muss die gewählte Anwendung in der normalen Bestätigung unterscheiden.
    [Theory]
    [InlineData("de", "Einfaches Beispiel", "Komplexes Beispiel", "ja", "Ist das richtig", "Meinten Sie")]
    [InlineData("en", "Simple example", "Complex example", "yes", "Is that correct", "Did you mean")]
    [InlineData("fr", "Exemple simple", "Exemple complexe", "oui", "Est-ce correct", "Vouliez-vous dire")]
    [InlineData("es", "Ejemplo sencillo", "Ejemplo complejo", "si", "Es correcto", "Queria decir")]
    [InlineData("it", "Esempio semplice", "Esempio complesso", "si", "E corretto", "Intendevi")]
    public async Task ExecuteAsync_ExactUnambiguousNameAtLowConfidence_RoutesToCleanConfirm_AndLaunches(
        string isoCode,
        string simpleName,
        string complexName,
        string confirmWord,
        string cleanConfirmMarker,
        string hedgeMarker)
    {
        var fixture = new FormsCatalogDialogFixture<QueuedSpeechInputClient>(new());
        var speechClient = fixture.SpeechClient;
        var tts = fixture.Tts;

        var catalog = CreateCatalog(
            new VoiceDialogSettings { ConfirmationPolicy = ConfirmationPolicy.Always },
            CreateExampleApplication("sample.simple", ("Einfaches Beispiel", "Simple example", "Exemple simple", "Ejemplo sencillo", "Esempio semplice")),
            CreateExampleApplication("sample.complex", ("Komplexes Beispiel", "Complex example", "Exemple complexe", "Ejemplo complejo", "Esempio complesso")));

        await SelectionDialogTestSpeech.EnqueueUtterancesAsync(
            speechClient,
            (simpleName, 63),
            (confirmWord, 95));
        var dialog = fixture.CreateDialog(catalog);

        var result = await dialog.ExecuteAsync(isoCode, CancellationToken.None);

        Assert.False(result.WasCancelled);
        Assert.Equal("sample.simple", result.SelectedApplicationId);

        var calls = tts.Calls.ToArray();
        var confirmCall = calls[^2].Text;
        Assert.Contains(simpleName, confirmCall, StringComparison.Ordinal);
        Assert.Contains(cleanConfirmMarker, confirmCall, StringComparison.Ordinal);
        Assert.DoesNotContain(hedgeMarker, confirmCall, StringComparison.Ordinal);
        Assert.Contains(simpleName, calls[^1].Text, StringComparison.Ordinal);
        _ = complexName;
    }

    [Fact]
    public async Task ExecuteAsync_WhenConfirmationPolicyAmbiguous_ExactNameSkipsConfirmation()
    {
        var fixture = new FormsCatalogDialogFixture<QueuedSpeechInputClient>(new());
        var speechClient = fixture.SpeechClient;
        var tts = fixture.Tts;

        var catalog = CreateAlphaBetaCatalog(
            new VoiceDialogSettings { ConfirmationPolicy = ConfirmationPolicy.Ambiguous });

        await SelectionDialogTestSpeech.EnqueueUtterancesAsync(speechClient, ("Alpha", 95));
        var dialog = fixture.CreateDialog(catalog);

        var result = await dialog.ExecuteAsync("de", CancellationToken.None);

        Assert.False(result.WasCancelled);
        Assert.Equal("alpha", result.SelectedApplicationId);
        Assert.Equal(1, speechClient.RecordCallCount);
        Assert.Equal(1, speechClient.SpeechToTextCallCount);

        var calls = tts.Calls.ToArray();
        Assert.Equal(5, calls.Length);
        Assert.DoesNotContain(calls, call => call.Text.Contains("Ist das richtig", StringComparison.Ordinal));
        Assert.Contains("Alpha", calls[^1].Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ExecuteAsync_WhenConfirmationPolicyAmbiguous_PartialNameRequiresConfirmation()
    {
        var fixture = new FormsCatalogDialogFixture<QueuedSpeechInputClient>(new());
        var speechClient = fixture.SpeechClient;
        var tts = fixture.Tts;

        var catalog = CreateAlphaBetaCatalog(
            new VoiceDialogSettings { ConfirmationPolicy = ConfirmationPolicy.Ambiguous });

        await SelectionDialogTestSpeech.EnqueueUtterancesAsync(
            speechClient,
            ("Alp", 95),
            ("ja", 95));
        var dialog = fixture.CreateDialog(catalog);

        var result = await dialog.ExecuteAsync("de", CancellationToken.None);

        Assert.False(result.WasCancelled);
        Assert.Equal("alpha", result.SelectedApplicationId);
        Assert.Equal(2, speechClient.RecordCallCount);
        Assert.Equal(2, speechClient.SpeechToTextCallCount);

        var calls = tts.Calls.ToArray();
        Assert.Equal(6, calls.Length);
        Assert.Contains("Alpha", calls[^2].Text, StringComparison.Ordinal);
        Assert.Contains("Ist das richtig", calls[^2].Text, StringComparison.Ordinal);
        Assert.Contains("Alpha", calls[^1].Text, StringComparison.Ordinal);
    }
}

[Collection(nameof(FormsCatalogDialogTests))]
public sealed class FormsCatalogDialogInitialTranscriptTests
{
    [Fact]
    public async Task ExecuteAsync_WhenInitialTranscriptIsExactAndHighConfidence_SelectsWithoutListeningCapture()
    {
        var fixture = new FormsCatalogDialogFixture<QueuedSpeechInputClient>(new());
        var speechClient = fixture.SpeechClient;
        var tts = fixture.Tts;

        var catalog = CreateAlphaBetaCatalog(
            new VoiceDialogSettings { ConfirmationPolicy = ConfirmationPolicy.Never });
        var dialog = fixture.CreateDialog(catalog, new NoOpSpeechAssistantTrace());

        var result = await dialog.ExecuteAsync(
            "de",
            "test-correlation",
            new AppSpeechTranscript("Alpha", ConfidencePercent: 95),
            CancellationToken.None);

        Assert.False(result.WasCancelled);
        Assert.Equal("alpha", result.SelectedApplicationId);
        Assert.Equal(0, speechClient.RecordCallCount);
        Assert.Equal(0, speechClient.SpeechToTextCallCount);
        Assert.Collection(
            tts.Calls,
            call => Assert.Contains("Alpha", call.Text, StringComparison.Ordinal));
    }

    [Fact]
    public async Task ExecuteAsync_WhenInitialTranscriptConfidenceIsAbsent_ConfirmsBeforeLaunch()
    {
        var fixture = new FormsCatalogDialogFixture<QueuedSpeechInputClient>(new());
        var speechClient = fixture.SpeechClient;
        var tts = fixture.Tts;
        var catalog = CreateAlphaBetaCatalog(
            new VoiceDialogSettings { ConfirmationPolicy = ConfirmationPolicy.Never });

        await SelectionDialogTestSpeech.EnqueueUtterancesAsync(speechClient, ("ja", 95));
        var dialog = fixture.CreateDialog(catalog);

        var result = await dialog.ExecuteAsync(
            "de",
            "test-correlation",
            new AppSpeechTranscript("Alpha", ConfidencePercent: null),
            CancellationToken.None);

        Assert.False(result.WasCancelled);
        Assert.Equal("alpha", result.SelectedApplicationId);
        Assert.Equal(1, speechClient.RecordCallCount);
        Assert.Equal(1, speechClient.SpeechToTextCallCount);
        Assert.Contains(
            tts.Calls,
            call => call.Text.Contains("Alpha", StringComparison.Ordinal)
                && call.Text.Contains("Ist das richtig", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(ConfirmationPolicy.Ambiguous)]
    [InlineData(ConfirmationPolicy.Never)]
    public async Task ExecuteAsync_WhenInitialTranscriptHasAmbiguousApplicationCandidate_ConfirmsBeforeLaunch(
        ConfirmationPolicy confirmationPolicy)
    {
        var fixture = new FormsCatalogDialogFixture<QueuedSpeechInputClient>(new());
        var speechClient = fixture.SpeechClient;
        var tts = fixture.Tts;

        var catalog = CreateAlphaBetaCatalog(
            new VoiceDialogSettings { ConfirmationPolicy = confirmationPolicy });

        await SelectionDialogTestSpeech.EnqueueUtterancesAsync(speechClient, ("ja", 95));
        var dialog = fixture.CreateDialog(catalog);

        var result = await dialog.ExecuteAsync(
            "de",
            "test-correlation",
            new AppSpeechTranscript("Alp", ConfidencePercent: 95),
            CancellationToken.None);

        Assert.False(result.WasCancelled);
        Assert.Equal("alpha", result.SelectedApplicationId);
        Assert.Equal(1, speechClient.RecordCallCount);
        Assert.Equal(1, speechClient.SpeechToTextCallCount);
        var calls = tts.Calls.ToArray();
        Assert.Equal(2, calls.Length);
        Assert.Contains("Alpha", calls[0].Text, StringComparison.Ordinal);
        Assert.Contains("Ist das richtig", calls[0].Text, StringComparison.Ordinal);
        Assert.Contains("Alpha", calls[1].Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ExecuteAsync_WhenInitialTranscriptDoesNotResolveToCatalogIntent_FallsBackToAnnouncement()
    {
        var fixture = new FormsCatalogDialogFixture<QueuedSpeechInputClient>(new());
        var speechClient = fixture.SpeechClient;
        var tts = fixture.Tts;

        var catalog = CreateAlphaBetaCatalog(
            new VoiceDialogSettings { ConfirmationPolicy = ConfirmationPolicy.Never });

        await SelectionDialogTestSpeech.EnqueueUtterancesAsync(speechClient, ("zwei", 95));
        var dialog = fixture.CreateDialog(catalog);

        var result = await dialog.ExecuteAsync(
            "de",
            "test-correlation",
            new AppSpeechTranscript("bitte Anwendungskatalog oeffnen", ConfidencePercent: 95),
            CancellationToken.None);

        Assert.False(result.WasCancelled);
        Assert.Equal("beta", result.SelectedApplicationId);
        Assert.Equal(1, speechClient.RecordCallCount);
        Assert.Contains(
            tts.Calls,
            call => call.Text.Contains("Nummer 1", StringComparison.Ordinal)
                && call.Text.Contains("Alpha", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ExecuteAsync_WhenInitialTranscriptIsPhaseInvalidAtEntry_FallsBackToAnnouncement()
    {
        var fixture = new FormsCatalogDialogFixture<QueuedSpeechInputClient>(new());
        var speechClient = fixture.SpeechClient;
        var tts = fixture.Tts;
        var trace = new RecordingSpeechAssistantTrace();

        var catalog = CreateAlphaBetaCatalog(
            new VoiceDialogSettings { ConfirmationPolicy = ConfirmationPolicy.Never });

        await SelectionDialogTestSpeech.EnqueueUtterancesAsync(speechClient, ("zwei", 95));
        var dialog = fixture.CreateDialog(catalog, trace);

        var result = await dialog.ExecuteAsync(
            "de",
            "test-correlation",
            new AppSpeechTranscript("okay", ConfidencePercent: 95),
            CancellationToken.None);

        Assert.False(result.WasCancelled);
        Assert.Equal("beta", result.SelectedApplicationId);
        Assert.Equal(1, speechClient.RecordCallCount);
        Assert.Equal(1, speechClient.SpeechToTextCallCount);
        Assert.Contains(
            tts.Calls,
            call => call.Text.Contains("Nummer 1", StringComparison.Ordinal)
                && call.Text.Contains("Alpha", StringComparison.Ordinal));
        Assert.DoesNotContain(
            tts.Calls,
            call => call.Text.Contains("Das habe ich nicht verstanden", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(
            trace.Entries,
            entry => entry.Message == "Application catalog dialog discarded the prefetched transcript because it was not actionable.");
        Assert.Contains(
            trace.Entries,
            entry => entry.Message == "Selection runtime starts without a prefetched transcript.");
        Assert.DoesNotContain(
            trace.Entries,
            entry => entry.Message == "Application catalog dialog accepted the prefetched transcript for the first listening turn.");
        Assert.DoesNotContain(
            trace.Entries,
            entry => entry.Message == "Selection runtime starts with a prefetched transcript.");
    }
}

[Collection(nameof(FormsCatalogDialogTests))]
public sealed class FormsCatalogDialogLanguageChangeTests
{
    [Fact]
    public async Task ExecuteAsync_WhenUserRequestsLanguageChange_PersistsLanguageAndRestartsCatalog()
    {
        var fixture = new FormsCatalogDialogFixture<QueuedSpeechInputClient>(new());
        var speechClient = fixture.SpeechClient;
        var tts = fixture.Tts;
        var userLanguageState = fixture.LanguageState;
        userLanguageState.SetSelectedIsoCode("de");

        var catalog = CreateAlphaBetaCatalog(
            new VoiceDialogSettings { ConfirmationPolicy = ConfirmationPolicy.Never },
            supportedLanguages: ["de", "en"]);

        await SelectionDialogTestSpeech.EnqueueUtterancesAsync(
            speechClient,
            ("sprache wechseln", 95),
            ("englisch", 95),
            ("ja", 95),
            ("one", 95));
        var dialog = fixture.CreateDialog(catalog);

        var result = await dialog.ExecuteAsync("de", CancellationToken.None);

        Assert.False(result.WasCancelled);
        Assert.Equal("alpha", result.SelectedApplicationId);
        Assert.Equal("en", result.EffectiveIsoCode);
        Assert.Equal("en", userLanguageState.SelectedIsoCode);
        Assert.Contains(
            tts.Calls,
            call => call.LanguageCode == "en"
                && call.Text.Contains("There are 2 applications", StringComparison.Ordinal));
        Assert.Contains(
            tts.Calls,
            call => call.LanguageCode == "en"
                && call.Text.Contains("Say the number or name", StringComparison.Ordinal));
        Assert.DoesNotContain(tts.Calls, call => call.Text.Contains("Einstellungen", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ExecuteAsync_WhenUserDeclinesLanguageChange_SpeaksLanguageKeptAndStaysInCurrentLanguage()
    {
        var fixture = new FormsCatalogDialogFixture<QueuedSpeechInputClient>(new());
        var speechClient = fixture.SpeechClient;
        var tts = fixture.Tts;
        var userLanguageState = fixture.LanguageState;
        userLanguageState.SetSelectedIsoCode("de");

        var catalog = CreateAlphaBetaCatalog(
            new VoiceDialogSettings { ConfirmationPolicy = ConfirmationPolicy.Never },
            supportedLanguages: ["de", "en"]);

        await SelectionDialogTestSpeech.EnqueueUtterancesAsync(
            speechClient,
            ("sprache wechseln", 95),
            ("englisch", 95),
            ("nein", 95),
            ("eins", 95));
        var dialog = fixture.CreateDialog(catalog);

        var result = await dialog.ExecuteAsync("de", CancellationToken.None);

        Assert.False(result.WasCancelled);
        Assert.Equal("alpha", result.SelectedApplicationId);
        Assert.Equal("de", result.EffectiveIsoCode);
        Assert.Equal("de", userLanguageState.SelectedIsoCode);
        Assert.Contains(
            tts.Calls,
            call => call.Text.Contains("Die Sprache bleibt", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ExecuteAsync_WhenUserCancelsLanguageChangeConfirmation_ExitsDialogWithSpokenCancel()
    {
        var fixture = new FormsCatalogDialogFixture<QueuedSpeechInputClient>(new());
        var speechClient = fixture.SpeechClient;
        var tts = fixture.Tts;
        var userLanguageState = fixture.LanguageState;
        var trace = new RecordingSpeechAssistantTrace();
        userLanguageState.SetSelectedIsoCode("de");

        var catalog = CreateAlphaBetaCatalog(
            new VoiceDialogSettings { ConfirmationPolicy = ConfirmationPolicy.Never },
            supportedLanguages: ["de", "en"]);

        await SelectionDialogTestSpeech.EnqueueUtterancesAsync(
            speechClient,
            ("sprache wechseln", 95),
            ("englisch", 95),
            ("abbrechen", 95),
            ("eins", 95));
        var dialog = fixture.CreateDialog(catalog, trace);

        var result = await dialog.ExecuteAsync("de", "language-change-cancel", CancellationToken.None);

        // Abbrechen an der Sprachwechselbestätigung beendet den Dialog mit Rückmeldung; Nein behält die Sprache und setzt die Auswahl fort.
        Assert.True(result.WasCancelled);
        Assert.Equal("de", userLanguageState.SelectedIsoCode);
        var terminalPrompt = Assert.Single(
            tts.Calls,
            call => call.Text.Contains("abgebrochen", StringComparison.Ordinal));
        Assert.Contains(
            trace.Entries,
            entry => entry.Message ==
                "catalog-selection event=prompt_scheduled promptId=selection.cancelled promptSha256=" +
                ComputePromptSha256(terminalPrompt.Text));
    }

    [Fact]
    public async Task ExecuteAsync_WhenLanguageChangeConfirmationCaptureIsExhausted_TracesAppliedCaptureTerminal()
    {
        var fixture = new FormsCatalogDialogFixture<ScriptedSpeechInputClient>(new());
        var speechClient = fixture.SpeechClient;
        var tts = fixture.Tts;
        var userLanguageState = fixture.LanguageState;
        var trace = new RecordingSpeechAssistantTrace();
        userLanguageState.SetSelectedIsoCode("de");
        var catalog = CreateAlphaBetaCatalog(
            new VoiceDialogSettings
            {
                ConfirmationPolicy = ConfirmationPolicy.Never,
                MaxRetries = 0
            },
            supportedLanguages: ["de", "en"]);
        var utterance = new CapturedSpeechAudio(SpeechAudioMimeType.Pcm, [Array.Empty<byte>()]);
        await speechClient.Script.EnqueueRecordStepAsync(_ => Task.FromResult(utterance));
        await speechClient.Script.EnqueueRecordStepAsync(_ => Task.FromResult(utterance));
        await speechClient.Script.EnqueueRecordStepAsync(
            _ => Task.FromException<CapturedSpeechAudio>(
                new OperationCanceledException("Synthetic language-confirmation capture interruption.")));
        speechClient.Script.EnqueueTranscript("sprache wechseln", confidencePercent: 95);
        speechClient.Script.EnqueueTranscript("englisch", confidencePercent: 95);
        var dialog = fixture.CreateDialog(catalog, trace);

        var result = await dialog.ExecuteAsync(
            "de",
            "language-change-capture-terminal",
            CancellationToken.None);

        Assert.True(result.WasCancelled);
        Assert.Equal(DialogCancellationReason.CaptureFaultBudgetExhausted, result.CancellationReason);
        Assert.Equal("de", userLanguageState.SelectedIsoCode);
        var terminalPrompt = Assert.Single(
            tts.Calls,
            call => call.Text.Contains("Aufnahmefehler", StringComparison.Ordinal));
        var terminalDigest = ComputePromptSha256(terminalPrompt.Text);
        Assert.Contains(
            trace.Entries,
            entry => entry.Message ==
                $"catalog-selection event=prompt_scheduled promptId=selection.cancelled promptSha256={terminalDigest}");
        Assert.DoesNotContain(
            trace.Entries,
            entry => entry.Message ==
                $"catalog-selection event=prompt_scheduled promptId=selection.listening promptSha256={terminalDigest}");
    }
}

[Collection(nameof(FormsCatalogDialogTests))]
public sealed class FormsCatalogDialogTerminationTests
{
    [Fact]
    public async Task ExecuteAsync_WhenMaxRetriesIsZero_FirstCaptureFailureTerminatesWithoutConstructionCrash()
    {
        var fixture = new FormsCatalogDialogFixture<ScriptedSpeechInputClient>(new());
        var speechClient = fixture.SpeechClient;
        var tts = fixture.Tts;
        var trace = new RecordingSpeechAssistantTrace();
        var catalog = CreateAlphaBetaCatalog(
            new VoiceDialogSettings
            {
                ConfirmationPolicy = ConfirmationPolicy.Never,
                MaxRetries = 0
            });
        await speechClient.Script.EnqueueRecordStepAsync(
            _ => Task.FromException<CapturedSpeechAudio>(
                new OperationCanceledException("Synthetic capture interruption.")));
        var dialog = fixture.CreateDialog(catalog, trace);

        var result = await dialog.ExecuteAsync("de", CancellationToken.None);

        Assert.True(result.WasCancelled);
        Assert.Equal(DialogCancellationReason.CaptureFaultBudgetExhausted, result.CancellationReason);
        Assert.Equal(1, speechClient.RecordCallCount);
        var terminalPrompt = Assert.Single(
            tts.Calls,
            call => call.Text.Contains("Aufnahmefehler", StringComparison.Ordinal));
        Assert.Contains(
            trace.Entries,
            entry => entry.Message ==
                "catalog-selection event=prompt_scheduled promptId=selection.cancelled promptSha256=" +
                ComputePromptSha256(terminalPrompt.Text));
    }

    [Fact]
    public async Task ExecuteAsync_WhenUserCancelsDirectlyFromListening_TracesCancelledPromptFromAppliedTerminal()
    {
        var fixture = new FormsCatalogDialogFixture<QueuedSpeechInputClient>(new());
        var speechClient = fixture.SpeechClient;
        var tts = fixture.Tts;
        var trace = new RecordingSpeechAssistantTrace();
        var catalog = CreateAlphaBetaCatalog(
            new VoiceDialogSettings { ConfirmationPolicy = ConfirmationPolicy.Never });

        await SelectionDialogTestSpeech.EnqueueUtterancesAsync(speechClient, ("abbrechen", 95));
        var dialog = fixture.CreateDialog(catalog, trace);

        var result = await dialog.ExecuteAsync(
            "de",
            "application-direct-cancel",
            CancellationToken.None);

        Assert.True(result.WasCancelled);
        Assert.Equal(DialogCancellationReason.UserCancelled, result.CancellationReason);
        var terminalPrompt = Assert.Single(
            tts.Calls,
            call => call.Text.Contains("abgebrochen", StringComparison.Ordinal));
        var terminalDigest = ComputePromptSha256(terminalPrompt.Text);
        Assert.Contains(
            trace.Entries,
            entry => entry.Message ==
                $"catalog-selection event=prompt_scheduled promptId=selection.cancelled promptSha256={terminalDigest}");
        Assert.DoesNotContain(
            trace.Entries,
            entry => entry.Message ==
                $"catalog-selection event=prompt_scheduled promptId=selection.listening promptSha256={terminalDigest}");
    }

    [Fact]
    public async Task ExecuteAsync_WhenIsoCodeIsInvalid_ThrowsArgumentException()
    {
        var fixture = new FormsCatalogDialogFixture<QueuedSpeechInputClient>(new());
        var catalog = CreateCatalog(
            new VoiceDialogSettings { ConfirmationPolicy = ConfirmationPolicy.Never },
            CreateApplication("alpha", "Alpha", supportedLanguages: ["de"]));
        var dialog = fixture.CreateDialog(catalog, new NoOpSpeechAssistantTrace());

        await Assert.ThrowsAsync<ArgumentException>(() => dialog.ExecuteAsync("german", CancellationToken.None));
    }

    [Fact]
    public async Task ExecuteAsync_WhenCatalogLoadFails_PropagatesFailure()
    {
        var mdaCatalog = new Mock<IFormsCatalogDataClient>(MockBehavior.Strict);
        mdaCatalog
            .Setup(client => client.GetFormsCatalogAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("boom"));

        var fixture = new FormsCatalogDialogFixture<QueuedSpeechInputClient>(new());
        var dialog = fixture.CreateDialog(mdaCatalog.Object);

        await Assert.ThrowsAsync<InvalidOperationException>(() => dialog.ExecuteAsync("de", CancellationToken.None));
        mdaCatalog.VerifyAll();
    }
}

internal static class FormsCatalogDialogTestEvidence
{
    internal static string ComputePromptSha256(string text)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
}

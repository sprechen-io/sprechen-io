using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using AppSpeechTranscript = Sprechen.Speech.App.Contracts.Services.SpeechTranscript;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormsCatalogDialogTestCatalog;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormsCatalogDialogFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.SelectionDialogScenarioAssertions;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormsCatalogDialogTests))]
public sealed class FormsCatalogDialogTests
{
    [Fact]
    public async Task ExecuteAsync_FiltersApplicationsByLanguage()
    {
        var fixture = new FormsCatalogDialogFixture();
        var trace = new RecordingSpeechAssistantTrace();

        var catalog = CreateCatalog(
            new VoiceDialogSettings { ConfirmationPolicy = ConfirmationPolicy.Never },
            CreateApplication("app.de", "Deutsch App", supportedLanguages: ["de"]),
            CreateApplication("app.en", "English App", supportedLanguages: ["en"]));

        var dialog = await fixture.CreateListeningDialogAsync(catalog, [("eins", 95)], trace);

        var result = await dialog.ExecuteAsync("de", "application-selection", CancellationToken.None);

        AssertApplicationSelected("app.de", result);
        Assert.Equal(1, result.FormCount);

        AssertSpeechTurns(fixture.SpeechClient, 1);

        var calls = fixture.Tts.Calls.ToArray();
        Assert.Equal(2, calls.Length);
        Assert.Contains("Deutsch App", calls[0].Text);
        Assert.Contains("Deutsch App", calls[1].Text);
        SelectionDialogEvidence.AssertLaunch(trace, "application-selection", "app.de", calls[0].Text, calls[1].Text);
    }

    [Fact]
    public async Task ExecuteAsync_WhenListeningInputIsUnrecognized_SpeaksUnrecognizedPromptAndReListens()
    {
        var fixture = new FormsCatalogDialogFixture();

        var dialog = await fixture.CreateAlphaBetaListeningDialogAsync(ConfirmationPolicy.Never, [("ja", 95), ("eins", 95)]);

        var result = await dialog.ExecuteAsync("de", CancellationToken.None);

        AssertApplicationSelected("alpha", result);
        AssertUnrecognizedRetry(fixture.SpeechClient, fixture.Tts);
    }

    [Fact]
    public async Task ExecuteAsync_SearchUsesTags_AndSelectionByNumberUsesFilteredResults()
    {
        var fixture = new FormsCatalogDialogFixture();

        var catalog = CreateCatalog(
            new VoiceDialogSettings { ConfirmationPolicy = ConfirmationPolicy.Never },
            CreateApplication("alpha", "Alpha", supportedLanguages: ["de"], tags: ["other"]),
            CreateApplication("beta", "Beta", supportedLanguages: ["de"], tags: ["target"]));

        var dialog = await fixture.CreateListeningDialogAsync(catalog, [("suche nach target", 95), ("zwei", 95)]);

        var result = await dialog.ExecuteAsync("de", CancellationToken.None);

        AssertApplicationSelected("beta", result);

        AssertSpeechTurns(fixture.SpeechClient, 2);

        var calls = fixture.Tts.Calls.ToArray();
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
        var fixture = new FormsCatalogDialogFixture();
        var trace = new RecordingSpeechAssistantTrace();
        var dialog = await fixture.CreateAlphaBetaListeningDialogAsync(
            ConfirmationPolicy.Never,
            [($"suche nach {secretQuery}", 95), ("eins", 95)], trace);

        var result = await dialog.ExecuteAsync(
            "de",
            "application-selection-privacy",
            CancellationToken.None);

        AssertApplicationSelected("alpha", result);
        SelectionDialogEvidence.AssertPrivateListeningPrompt(trace, fixture.Tts, secretQuery);
    }

    [Fact]
    public async Task ExecuteAsync_WhenUserSelectedInformalPoliteness_UsesInformalSystemPrompt()
    {
        var fixture = new FormsCatalogDialogFixture();
        fixture.LanguageState.SetSelectedPolitenessLevel(PolitenessLevel.Informal);

        var dialog = await fixture.CreateAlphaBetaListeningDialogAsync(ConfirmationPolicy.Never, [("eins", 95)]);

        var result = await dialog.ExecuteAsync("de", CancellationToken.None);

        Assert.False(result.WasCancelled);
        var calls = fixture.Tts.Calls.ToArray();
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
        var fixture = new FormsCatalogDialogFixture();

        var dialog = await fixture.CreateAlphaBetaListeningDialogAsync(
            ConfirmationPolicy.Always,
            [("eins", 95), ("ja", 95)]);

        var result = await dialog.ExecuteAsync("de", CancellationToken.None);

        AssertApplicationSelected("alpha", result);
        AssertSpeechTurns(fixture.SpeechClient, 2);

        fixture.AssertAlphaConfirmationThenLaunch();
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
        var fixture = new FormsCatalogDialogFixture();

        var catalog = CreateCatalog(
            new VoiceDialogSettings { ConfirmationPolicy = ConfirmationPolicy.Always },
            CreateExampleApplication("sample.simple", ("Einfaches Beispiel", "Simple example", "Exemple simple", "Ejemplo sencillo", "Esempio semplice")),
            CreateExampleApplication("sample.complex", ("Komplexes Beispiel", "Complex example", "Exemple complexe", "Ejemplo complejo", "Esempio complesso")));

        var dialog = await fixture.CreateListeningDialogAsync(catalog, [(simpleName, 63), (confirmWord, 95)]);

        var result = await dialog.ExecuteAsync(isoCode, CancellationToken.None);

        AssertApplicationSelected("sample.simple", result);

        var calls = fixture.Tts.Calls.ToArray();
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
        var fixture = new FormsCatalogDialogFixture();

        var dialog = await fixture.CreateAlphaBetaListeningDialogAsync(ConfirmationPolicy.Ambiguous, [("Alpha", 95)]);

        var result = await dialog.ExecuteAsync("de", CancellationToken.None);

        AssertApplicationSelected("alpha", result);
        AssertSpeechTurns(fixture.SpeechClient, 1);

        var calls = fixture.Tts.Calls.ToArray();
        Assert.Equal(5, calls.Length);
        Assert.DoesNotContain(calls, call => call.Text.Contains("Ist das richtig", StringComparison.Ordinal));
        Assert.Contains("Alpha", calls[^1].Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ExecuteAsync_WhenConfirmationPolicyAmbiguous_PartialNameRequiresConfirmation()
    {
        var fixture = new FormsCatalogDialogFixture();

        var dialog = await fixture.CreateAlphaBetaListeningDialogAsync(
            ConfirmationPolicy.Ambiguous,
            [("Alp", 95), ("ja", 95)]);

        var result = await dialog.ExecuteAsync("de", CancellationToken.None);

        AssertApplicationSelected("alpha", result);
        AssertSpeechTurns(fixture.SpeechClient, 2);

        fixture.AssertAlphaConfirmationThenLaunch();
    }
}

[Collection(nameof(FormsCatalogDialogTests))]
public sealed class FormsCatalogDialogInitialTranscriptTests
{
    [Fact]
    public async Task ExecuteAsync_WhenInitialTranscriptIsExactAndHighConfidence_SelectsWithoutListeningCapture()
    {
        var fixture = new FormsCatalogDialogFixture();

        var catalog = CreateAlphaBetaCatalog(
            new VoiceDialogSettings { ConfirmationPolicy = ConfirmationPolicy.Never });
        var dialog = fixture.CreateDialog(catalog, new NoOpSpeechAssistantTrace());

        var result = await dialog.ExecuteAsync(
            "de",
            "test-correlation",
            new AppSpeechTranscript("Alpha", ConfidencePercent: 95),
            CancellationToken.None);

        AssertApplicationSelected("alpha", result);
        AssertSpeechTurns(fixture.SpeechClient, 0);
        Assert.Collection(
            fixture.Tts.Calls,
            call => Assert.Contains("Alpha", call.Text, StringComparison.Ordinal));
    }

    [Fact]
    public async Task ExecuteAsync_WhenInitialTranscriptConfidenceIsAbsent_ConfirmsBeforeLaunch()
    {
        var fixture = new FormsCatalogDialogFixture();
        var dialog = await fixture.CreateAlphaBetaListeningDialogAsync(ConfirmationPolicy.Never, [("ja", 95)]);

        var result = await dialog.ExecuteAsync(
            "de",
            "test-correlation",
            new AppSpeechTranscript("Alpha", ConfidencePercent: null),
            CancellationToken.None);

        AssertApplicationSelected("alpha", result);
        AssertSpeechTurns(fixture.SpeechClient, 1);
        Assert.Contains(
            fixture.Tts.Calls,
            call => call.Text.Contains("Alpha", StringComparison.Ordinal)
                && call.Text.Contains("Ist das richtig", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(ConfirmationPolicy.Ambiguous)]
    [InlineData(ConfirmationPolicy.Never)]
    public async Task ExecuteAsync_WhenInitialTranscriptHasAmbiguousApplicationCandidate_ConfirmsBeforeLaunch(
        ConfirmationPolicy confirmationPolicy)
    {
        var fixture = new FormsCatalogDialogFixture();

        var dialog = await fixture.CreateAlphaBetaListeningDialogAsync(confirmationPolicy, [("ja", 95)]);

        var result = await dialog.ExecuteAsync(
            "de",
            "test-correlation",
            new AppSpeechTranscript("Alp", ConfidencePercent: 95),
            CancellationToken.None);

        AssertApplicationSelected("alpha", result);
        AssertSpeechTurns(fixture.SpeechClient, 1);
        var calls = fixture.Tts.Calls.ToArray();
        Assert.Equal(2, calls.Length);
        Assert.Contains("Alpha", calls[0].Text, StringComparison.Ordinal);
        Assert.Contains("Ist das richtig", calls[0].Text, StringComparison.Ordinal);
        Assert.Contains("Alpha", calls[1].Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ExecuteAsync_WhenInitialTranscriptDoesNotResolveToCatalogIntent_FallsBackToAnnouncement()
    {
        var fixture = new FormsCatalogDialogFixture();

        var dialog = await fixture.CreateAlphaBetaListeningDialogAsync(ConfirmationPolicy.Never, [("zwei", 95)]);

        var result = await dialog.ExecuteAsync(
            "de",
            "test-correlation",
            new AppSpeechTranscript("bitte Anwendungskatalog oeffnen", ConfidencePercent: 95),
            CancellationToken.None);

        AssertApplicationSelected("beta", result);
        Assert.Equal(1, fixture.SpeechClient.RecordCallCount);
        fixture.AssertAlphaOfferedAsNumberOne();
    }

    [Fact]
    public async Task ExecuteAsync_WhenInitialTranscriptIsPhaseInvalidAtEntry_FallsBackToAnnouncement()
    {
        var fixture = new FormsCatalogDialogFixture();
        var trace = new RecordingSpeechAssistantTrace();

        var dialog = await fixture.CreateAlphaBetaListeningDialogAsync(ConfirmationPolicy.Never, [("zwei", 95)], trace);

        var result = await dialog.ExecuteAsync(
            "de",
            "test-correlation",
            new AppSpeechTranscript("okay", ConfidencePercent: 95),
            CancellationToken.None);

        AssertApplicationSelected("beta", result);
        AssertSpeechTurns(fixture.SpeechClient, 1);
        fixture.AssertAlphaOfferedAsNumberOne();
        Assert.DoesNotContain(
            fixture.Tts.Calls,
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
        var fixture = new FormsCatalogDialogFixture();
        var dialog = await fixture.CreateLanguageChangeDialogAsync(("ja", 95), ("one", 95));

        var result = await dialog.ExecuteAsync("de", CancellationToken.None);

        AssertApplicationSelected("alpha", result);
        Assert.Equal("en", result.EffectiveIsoCode);
        Assert.Equal("en", fixture.LanguageState.SelectedIsoCode);
        Assert.Contains(
            fixture.Tts.Calls,
            call => call.LanguageCode == "en"
                && call.Text.Contains("There are 2 applications", StringComparison.Ordinal));
        Assert.Contains(
            fixture.Tts.Calls,
            call => call.LanguageCode == "en"
                && call.Text.Contains("Say the number or name", StringComparison.Ordinal));
        Assert.DoesNotContain(fixture.Tts.Calls, call => call.Text.Contains("Einstellungen", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ExecuteAsync_WhenUserDeclinesLanguageChange_SpeaksLanguageKeptAndStaysInCurrentLanguage()
    {
        var fixture = new FormsCatalogDialogFixture();
        var dialog = await fixture.CreateLanguageChangeDialogAsync(("nein", 95), ("eins", 95));

        var result = await dialog.ExecuteAsync("de", CancellationToken.None);

        AssertApplicationSelected("alpha", result);
        Assert.Equal("de", result.EffectiveIsoCode);
        Assert.Equal("de", fixture.LanguageState.SelectedIsoCode);
        Assert.Contains(
            fixture.Tts.Calls,
            call => call.Text.Contains("Die Sprache bleibt", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ExecuteAsync_WhenUserCancelsLanguageChangeConfirmation_ExitsDialogWithSpokenCancel()
    {
        var fixture = new FormsCatalogDialogFixture();
        var trace = new RecordingSpeechAssistantTrace();
        var dialog = await fixture.CreateLanguageChangeDialogAsync(("abbrechen", 95), ("eins", 95), trace);

        var result = await dialog.ExecuteAsync("de", "language-change-cancel", CancellationToken.None);

        // Abbrechen an der Sprachwechselbestätigung beendet den Dialog mit Rückmeldung; Nein behält die Sprache und setzt die Auswahl fort.
        Assert.True(result.WasCancelled);
        Assert.Equal("de", fixture.LanguageState.SelectedIsoCode);
        SelectionDialogEvidence.AssertCancelledPrompt(trace, fixture.Tts, "abgebrochen");
    }

    [Fact]
    public async Task ExecuteAsync_WhenLanguageChangeConfirmationCaptureIsExhausted_TracesAppliedCaptureTerminal()
    {
        var fixture = new FormsCatalogDialogFixture<ScriptedSpeechInputClient>(new());
        var trace = new RecordingSpeechAssistantTrace();
        fixture.LanguageState.SetSelectedIsoCode("de");
        var catalog = CreateAlphaBetaCatalog(
            new VoiceDialogSettings
            {
                ConfirmationPolicy = ConfirmationPolicy.Never,
                MaxRetries = 0
            },
            supportedLanguages: ["de", "en"]);
        var utterance = new CapturedSpeechAudio(SpeechAudioMimeType.Pcm, [Array.Empty<byte>()]);
        await fixture.SpeechClient.Script.EnqueueRecordStepAsync(_ => Task.FromResult(utterance));
        await fixture.SpeechClient.Script.EnqueueRecordStepAsync(_ => Task.FromResult(utterance));
        await SelectionDialogCaptureScript.EnqueueInterruptionAsync(fixture.SpeechClient, "Synthetic language-confirmation capture interruption.");
        fixture.SpeechClient.Script.EnqueueTranscript("sprache wechseln", confidencePercent: 95);
        fixture.SpeechClient.Script.EnqueueTranscript("englisch", confidencePercent: 95);
        var dialog = fixture.CreateDialog(catalog, trace);

        var result = await dialog.ExecuteAsync(
            "de",
            "language-change-capture-terminal",
            CancellationToken.None);

        Assert.True(result.WasCancelled);
        Assert.Equal(DialogCancellationReason.CaptureFaultBudgetExhausted, result.CancellationReason);
        Assert.Equal("de", fixture.LanguageState.SelectedIsoCode);
        SelectionDialogEvidence.AssertCancelledPromptReplacesListening(trace, fixture.Tts, "Aufnahmefehler");
    }
}

[Collection(nameof(FormsCatalogDialogTests))]
public sealed class FormsCatalogDialogTerminationTests
{
    [Fact]
    public async Task ExecuteAsync_WhenMaxRetriesIsZero_FirstCaptureFailureTerminatesWithoutConstructionCrash()
    {
        var fixture = new FormsCatalogDialogFixture<ScriptedSpeechInputClient>(new());
        var trace = new RecordingSpeechAssistantTrace();
        var catalog = CreateAlphaBetaCatalog(
            new VoiceDialogSettings
            {
                ConfirmationPolicy = ConfirmationPolicy.Never,
                MaxRetries = 0
            });
        await SelectionDialogCaptureScript.EnqueueInterruptionAsync(fixture.SpeechClient, "Synthetic capture interruption.");
        var dialog = fixture.CreateDialog(catalog, trace);

        var result = await dialog.ExecuteAsync("de", CancellationToken.None);

        Assert.True(result.WasCancelled);
        Assert.Equal(DialogCancellationReason.CaptureFaultBudgetExhausted, result.CancellationReason);
        Assert.Equal(1, fixture.SpeechClient.RecordCallCount);
        SelectionDialogEvidence.AssertCancelledPrompt(trace, fixture.Tts, "Aufnahmefehler");
    }

    [Fact]
    public async Task ExecuteAsync_WhenUserCancelsDirectlyFromListening_TracesCancelledPromptFromAppliedTerminal()
    {
        var fixture = new FormsCatalogDialogFixture();
        var trace = new RecordingSpeechAssistantTrace();
        var dialog = await fixture.CreateAlphaBetaListeningDialogAsync(ConfirmationPolicy.Never, [("abbrechen", 95)], trace);

        var result = await dialog.ExecuteAsync(
            "de",
            "application-direct-cancel",
            CancellationToken.None);

        Assert.True(result.WasCancelled);
        Assert.Equal(DialogCancellationReason.UserCancelled, result.CancellationReason);
        SelectionDialogEvidence.AssertCancelledPromptReplacesListening(trace, fixture.Tts, "abgebrochen");
    }

    [Fact]
    public async Task ExecuteAsync_WhenIsoCodeIsInvalid_ThrowsArgumentException()
    {
        var fixture = new FormsCatalogDialogFixture();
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

        var fixture = new FormsCatalogDialogFixture();
        var dialog = fixture.CreateDialog(mdaCatalog.Object);

        await Assert.ThrowsAsync<InvalidOperationException>(() => dialog.ExecuteAsync("de", CancellationToken.None));
        mdaCatalog.VerifyAll();
    }
}

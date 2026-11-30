using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormSelectionDialogFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.SelectionDialogScenarioAssertions;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormSelectionDialogTests))]
public sealed class FormSelectionDialogTests
{
    [Fact]
    public async Task ExecuteAsync_WhenPrerequisitesNotMet_DoesNotSelectFormAndKeepsListening()
    {
        var fixture = new FormSelectionDialogFixture();
        var application = FormSelectionDialogTestCatalog.CreateApplication(("part1", "Teil 1"), ("part2", "Teil 2"));
        application.Forms[1].PrerequisiteForms = ["part1"];
        var catalog = FormSelectionDialogTestCatalog.Create(application: application);

        var result = await fixture.RunListeningAsync([("zwei", 95), ("eins", 95)], catalog);

        AssertFormSelected("part1", result);

        var calls = fixture.Tts.Calls.ToArray();
        Assert.Equal(6, calls.Length);
        var prerequisitePrompt = Assert.Single(
            calls,
            call => call.Text.Contains("benötigt", StringComparison.Ordinal));
        Assert.Contains("Teil 2", prerequisitePrompt.Text, StringComparison.Ordinal);
        Assert.Contains("Teil 1", prerequisitePrompt.Text, StringComparison.Ordinal);
        Assert.Contains("Teil 1", calls[^1].Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ExecuteAsync_WhenListeningInputIsUnrecognized_SpeaksUnrecognizedPromptAndReListens()
    {
        var fixture = new FormSelectionDialogFixture();
        var result = await fixture.RunListeningAsync([("ja", 95), ("eins", 95)]);

        AssertFormSelected("a", result);
        AssertUnrecognizedRetry(fixture.SpeechClient, fixture.Tts);
    }

    [Fact]
    public async Task ExecuteAsync_WhenPolitenessInformal_UsesInformalAnnouncementPrompt()
    {
        var fixture = new FormSelectionDialogFixture();
        fixture.LanguageState.SetSelectedPolitenessLevel(PolitenessLevel.Informal);

        var result = await fixture.RunListeningAsync([("eins", 95)]);

        AssertFormSelected("a", result);

        var calls = fixture.Tts.Calls.ToArray();
        Assert.NotEmpty(calls);
        Assert.Contains("Sag 'alle Formulare'", calls[0].Text);
    }
}

[Collection(nameof(FormSelectionDialogTests))]
public sealed class FormSelectionDialogConfirmationTests
{
    [Fact]
    public async Task ExecuteAsync_WhenConfirmationPolicyAmbiguous_ConfirmsOnPartialNameMatch()
    {
        var fixture = new FormSelectionDialogFixture();
        var catalog = FormSelectionDialogTestCatalog.Create(
            new VoiceDialogSettings { ConfirmationPolicy = ConfirmationPolicy.Ambiguous },
            FormSelectionDialogTestCatalog.CreateApplication(("address", "Adressdaten"), ("summary", "Zusammenfassung")));

        var result = await fixture.RunListeningAsync([("adress", 95), ("ja", 95)], catalog);

        AssertFormSelected("address", result);

        AssertSpeechTurns(fixture.SpeechClient, 2);

        var calls = fixture.Tts.Calls.ToArray();
        Assert.Equal(6, calls.Length);
        Assert.Contains(calls, call =>
            call.Text.Contains("Adressdaten", StringComparison.Ordinal)
            && call.Text.Contains("richtig", StringComparison.Ordinal));
        Assert.Contains("Adressdaten", calls[^1].Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task LowConfidenceSelection_AsksHedge_InsteadOfSilentLaunch()
    {
        // Niedrige Konfidenz verlangt auch bei sonst automatischem Start eine Bestätigung mit dem verstandenen Wert.
        var fixture = new FormSelectionDialogFixture();
        var result = await fixture.RunListeningAsync([("eins", 40), ("ja", 95)]);

        AssertFormSelected("a", result);
        Assert.Equal(2, fixture.SpeechClient.RecordCallCount);
        Assert.Contains(fixture.Tts.Calls, call => call.Text.Contains("Ich habe Alpha verstanden", StringComparison.Ordinal));
    }

    [Fact]
    public async Task MidConfidenceSelection_AsksConfirmation_InsteadOfSilentLaunch()
    {
        // Konfidenz im Bestätigungsbereich führt zur neutralen Rückfrage.
        var fixture = new FormSelectionDialogFixture();
        var result = await fixture.RunListeningAsync([("eins", 70), ("ja", 95)]);

        AssertFormSelected("a", result);
        Assert.Equal(2, fixture.SpeechClient.RecordCallCount);
        Assert.Contains(fixture.Tts.Calls, call => call.Text.Contains("Alpha. Ist das richtig?", StringComparison.Ordinal));
        Assert.DoesNotContain(fixture.Tts.Calls, call => call.Text.Contains("verstanden", StringComparison.Ordinal));
    }

    [Fact]
    public async Task AtAcceptConfidenceSelection_LaunchesWithoutConfirmation()
    {
        // Ab der Annahmeschwelle ist keine zusätzliche Bestätigung erforderlich.
        var fixture = new FormSelectionDialogFixture();
        var result = await fixture.RunListeningAsync([("eins", 95)]);

        AssertFormSelected("a", result);
        Assert.Equal(1, fixture.SpeechClient.RecordCallCount);
        var calls = fixture.Tts.Calls.ToArray();
        Assert.Equal(5, calls.Length);
        Assert.Contains("Alpha", calls[^1].Text, StringComparison.Ordinal);
        Assert.DoesNotContain(calls, call => call.Text.Contains("Ist das richtig", StringComparison.Ordinal));
    }

    [Fact]
    public async Task AbsentConfidenceSelection_AsksConfirmationBeforeLaunch()
    {
        // Fehlende Konfidenz bleibt unbekannt und verlangt eine Bestätigung;
        // erst die anschließend ausreichend sichere Zustimmung erlaubt den Start.
        var fixture = new FormSelectionDialogFixture();
        var result = await fixture.RunListeningAsync([("eins", null), ("ja", 95)]);

        AssertFormSelected("a", result);
        Assert.Equal(2, fixture.SpeechClient.RecordCallCount);
        Assert.Contains(fixture.Tts.Calls, call => call.Text.Contains("Ist das richtig", StringComparison.Ordinal));
    }
}

[Collection(nameof(FormSelectionDialogTests))]
public sealed class FormSelectionDialogEvidenceTests
{
    [Fact]
    public async Task ExecuteAsync_WhenConfirmationPolicyNever_SelectsWithoutConfirming()
    {
        var fixture = new FormSelectionDialogFixture();
        var trace = new RecordingSpeechAssistantTrace();
        var dialog = await fixture.CreateListeningDialogAsync([("eins", 95)], trace: trace);

        var result = await dialog.ExecuteAsync(
            "de",
            "multi",
            "form-selection",
            Array.Empty<string>(),
            CancellationToken.None);

        AssertFormSelected("a", result);

        AssertSpeechTurns(fixture.SpeechClient, 1);

        var calls = fixture.Tts.Calls.ToArray();
        Assert.Equal(5, calls.Length);
        Assert.Contains("Nummer 1", calls[1].Text, StringComparison.Ordinal);
        Assert.Contains("Alpha", calls[1].Text, StringComparison.Ordinal);
        Assert.Contains("Nummer 2", calls[2].Text, StringComparison.Ordinal);
        Assert.Contains("Beta", calls[2].Text, StringComparison.Ordinal);
        Assert.Contains("Alpha", calls[^1].Text, StringComparison.Ordinal);
        SelectionDialogEvidence.AssertLaunch(
            trace,
            "form-selection",
            "a",
            string.Join(' ', calls.Take(4).Select(static call => call.Text)),
            calls[^1].Text);
    }

    [Fact]
    public async Task ExecuteAsync_WhenFormNameHasNoMatch_EvidenceHashesUserDerivedPromptWithoutLeakingName()
    {
        const string secretName = "form-geheimnis-xqz-7391";
        var fixture = new FormSelectionDialogFixture();
        var trace = new RecordingSpeechAssistantTrace();
        var dialog = await fixture.CreateListeningDialogAsync([(secretName, 95), ("eins", 95)], trace: trace);

        var result = await dialog.ExecuteAsync(
            "de",
            "multi",
            "form-selection-privacy",
            Array.Empty<string>(),
            CancellationToken.None);

        AssertFormSelected("a", result);
        SelectionDialogEvidence.AssertPrivateListeningPrompt(trace, fixture.Tts, secretName);
    }

    [Fact]
    public async Task ExecuteAsync_WhenUserCancelsDirectlyFromListening_TracesCancelledPromptFromAppliedTerminal()
    {
        var fixture = new FormSelectionDialogFixture();
        var trace = new RecordingSpeechAssistantTrace();
        var dialog = await fixture.CreateListeningDialogAsync([("abbrechen", 95)], trace: trace);

        var result = await dialog.ExecuteAsync(
            "de",
            "multi",
            "form-direct-cancel",
            Array.Empty<string>(),
            CancellationToken.None);

        Assert.True(result.WasCancelled);
        Assert.Equal(DialogCancellationReason.UserCancelled, result.CancellationReason);
        SelectionDialogEvidence.AssertCancelledPromptReplacesListening(trace, fixture.Tts, "abgebrochen");
    }

    [Fact]
    public async Task ExecuteAsync_WhenMaxRetriesIsZero_FirstCaptureFailureTerminatesWithoutConstructionCrash()
    {
        var speech = new SelectionDialogSpeechFixture<ScriptedSpeechInputClient>(new());
        var trace = new RecordingSpeechAssistantTrace();
        var catalog = FormSelectionDialogTestCatalog.Create(
            new VoiceDialogSettings
            {
                ConfirmationPolicy = ConfirmationPolicy.Never,
                MaxRetries = 0
            });
        await SelectionDialogCaptureScript.EnqueueInterruptionAsync(speech.SpeechClient, "Synthetic capture interruption.");
        var dialog = CreateDialog(catalog, speech.CreateTurnRunner(), speech.LanguageState, trace);

        var result = await dialog.ExecuteAsync("de", "multi", [], CancellationToken.None);

        Assert.True(result.WasCancelled);
        Assert.Equal(DialogCancellationReason.CaptureFaultBudgetExhausted, result.CancellationReason);
        Assert.Equal(1, speech.SpeechClient.RecordCallCount);
        SelectionDialogEvidence.AssertCancelledPrompt(trace, speech.Tts, "Aufnahmefehler");
    }
}

[Collection(nameof(FormSelectionDialogTests))]
public sealed class FormSelectionDialogValidationTests
{
    [Fact]
    public async Task ExecuteAsync_WhenIsoCodeIsInvalid_ThrowsArgumentException()
    {
        var dialog = CreateDialogWithUnusedSpeechInputs(FormSelectionDialogTestCatalog.Create(
            application: FormSelectionDialogTestCatalog.CreateApplication(("a", "Alpha"))));

        await Assert.ThrowsAsync<ArgumentException>(() => dialog.ExecuteAsync("german", "multi", Array.Empty<string>(), CancellationToken.None));
    }

    [Fact]
    public async Task ExecuteAsync_WhenApplicationIsMissing_ThrowsInvalidOperationException()
    {
        var dialog = CreateDialogWithUnusedSpeechInputs(FormSelectionDialogTestCatalog.Create(
            application: FormSelectionDialogTestCatalog.CreateApplication(("a", "Alpha"))));

        await Assert.ThrowsAsync<InvalidOperationException>(() => dialog.ExecuteAsync("de", "missing", Array.Empty<string>(), CancellationToken.None));
    }

    [Fact]
    public async Task ExecuteAsync_WhenApplicationHasNoForms_ThrowsInvalidOperationException()
    {
        var catalog = FormSelectionDialogTestCatalog.Create(
            application: new ApplicationDescriptor
            {
                ApplicationId = "empty",
                DisplayName = new LocalizedText { ["de"] = "Leer" },
                Description = new LocalizedText { ["de"] = "Leer" },
                SupportedLanguages = ["de"],
                DefaultLanguage = "de",
                Forms = []
            });

        var dialog = CreateDialogWithUnusedSpeechInputs(catalog);

        await Assert.ThrowsAsync<InvalidOperationException>(() => dialog.ExecuteAsync("de", "empty", Array.Empty<string>(), CancellationToken.None));
    }

    private static FormSelectionDialog CreateDialogWithUnusedSpeechInputs(FormsCatalog catalog)
    {
        var turnRunner = SelectionDialogTestSpeech.CreateTurnRunner(
            new QueuedSpeechInputClient(),
            new QueuedSpeechInputClient(),
            new QueuedSpeechInputClient(),
            new RecordingTextToSpeechPlayer());

        return FormSelectionDialogFixture.CreateDialog(catalog, turnRunner, new UserLanguageState());
    }
}

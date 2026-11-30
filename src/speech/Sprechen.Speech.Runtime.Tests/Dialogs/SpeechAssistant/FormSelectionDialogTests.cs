using System.Security.Cryptography;
using System.Text;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormSelectionDialogTests))]
public sealed class FormSelectionDialogTests
{
    [Fact]
    public async Task ExecuteAsync_WhenPrerequisitesNotMet_DoesNotSelectFormAndKeepsListening()
    {
        var fixture = new FormSelectionDialogFixture();
        var catalog = FormSelectionDialogTestCatalog.Create(
            application: new ApplicationDescriptor
            {
                ApplicationId = "multi",
                DisplayName = new LocalizedText { ["de"] = "multi" },
                Description = new LocalizedText { ["de"] = "multi" },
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
                        PrerequisiteForms = ["part1"]
                    }
                ]
            });

        await fixture.EnqueueUtterancesAsync(("zwei", 95), ("eins", 95));
        var dialog = fixture.CreateDialog(catalog);

        var result = await dialog.ExecuteAsync("de", "multi", Array.Empty<string>(), CancellationToken.None);

        Assert.False(result.WasCancelled);
        Assert.Equal("part1", result.SelectedFormId);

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
        await fixture.EnqueueUtterancesAsync(("ja", 95), ("eins", 95));
        var dialog = fixture.CreateDialog();

        var result = await dialog.ExecuteAsync("de", "multi", Array.Empty<string>(), CancellationToken.None);

        Assert.False(result.WasCancelled);
        Assert.Equal("a", result.SelectedFormId);
        Assert.Equal(2, fixture.SpeechClient.RecordCallCount);
        Assert.Contains(
            fixture.Tts.Calls,
            call => call.Text.Contains("Das habe ich nicht verstanden", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ExecuteAsync_WhenPolitenessInformal_UsesInformalAnnouncementPrompt()
    {
        var fixture = new FormSelectionDialogFixture();
        fixture.LanguageState.SetSelectedPolitenessLevel(PolitenessLevel.Informal);

        await fixture.EnqueueUtterancesAsync(("eins", 95));
        var dialog = fixture.CreateDialog();

        var result = await dialog.ExecuteAsync("de", "multi", Array.Empty<string>(), CancellationToken.None);

        Assert.False(result.WasCancelled);
        Assert.Equal("a", result.SelectedFormId);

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

        await fixture.EnqueueUtterancesAsync(("adress", 95), ("ja", 95));
        var dialog = fixture.CreateDialog(catalog);

        var result = await dialog.ExecuteAsync("de", "multi", Array.Empty<string>(), CancellationToken.None);

        Assert.False(result.WasCancelled);
        Assert.Equal("address", result.SelectedFormId);

        Assert.Equal(2, fixture.SpeechClient.RecordCallCount);
        Assert.Equal(2, fixture.SpeechClient.SpeechToTextCallCount);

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
        await fixture.EnqueueUtterancesAsync(("eins", 40), ("ja", 95));
        var dialog = fixture.CreateDialog();

        var result = await dialog.ExecuteAsync("de", "multi", Array.Empty<string>(), CancellationToken.None);

        Assert.False(result.WasCancelled);
        Assert.Equal("a", result.SelectedFormId);
        Assert.Equal(2, fixture.SpeechClient.RecordCallCount);
        Assert.Contains(fixture.Tts.Calls, call => call.Text.Contains("Ich habe Alpha verstanden", StringComparison.Ordinal));
    }

    [Fact]
    public async Task MidConfidenceSelection_AsksConfirmation_InsteadOfSilentLaunch()
    {
        // Konfidenz im Bestätigungsbereich führt zur neutralen Rückfrage.
        var fixture = new FormSelectionDialogFixture();
        await fixture.EnqueueUtterancesAsync(("eins", 70), ("ja", 95));
        var dialog = fixture.CreateDialog();

        var result = await dialog.ExecuteAsync("de", "multi", Array.Empty<string>(), CancellationToken.None);

        Assert.False(result.WasCancelled);
        Assert.Equal("a", result.SelectedFormId);
        Assert.Equal(2, fixture.SpeechClient.RecordCallCount);
        Assert.Contains(fixture.Tts.Calls, call => call.Text.Contains("Alpha. Ist das richtig?", StringComparison.Ordinal));
        Assert.DoesNotContain(fixture.Tts.Calls, call => call.Text.Contains("verstanden", StringComparison.Ordinal));
    }

    [Fact]
    public async Task AtAcceptConfidenceSelection_LaunchesWithoutConfirmation()
    {
        // Ab der Annahmeschwelle ist keine zusätzliche Bestätigung erforderlich.
        var fixture = new FormSelectionDialogFixture();
        await fixture.EnqueueUtterancesAsync(("eins", 95));
        var dialog = fixture.CreateDialog();

        var result = await dialog.ExecuteAsync("de", "multi", Array.Empty<string>(), CancellationToken.None);

        Assert.False(result.WasCancelled);
        Assert.Equal("a", result.SelectedFormId);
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
        await fixture.EnqueueUtterancesAsync(("eins", null), ("ja", 95));
        var dialog = fixture.CreateDialog();

        var result = await dialog.ExecuteAsync("de", "multi", Array.Empty<string>(), CancellationToken.None);

        Assert.False(result.WasCancelled);
        Assert.Equal("a", result.SelectedFormId);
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
        await fixture.EnqueueUtterancesAsync(("eins", 95));
        var dialog = fixture.CreateDialog(trace: trace);

        var result = await dialog.ExecuteAsync(
            "de",
            "multi",
            "form-selection",
            Array.Empty<string>(),
            CancellationToken.None);

        Assert.False(result.WasCancelled);
        Assert.Equal("a", result.SelectedFormId);

        Assert.Equal(1, fixture.SpeechClient.RecordCallCount);
        Assert.Equal(1, fixture.SpeechClient.SpeechToTextCallCount);

        var calls = fixture.Tts.Calls.ToArray();
        Assert.Equal(5, calls.Length);
        Assert.Contains("Nummer 1", calls[1].Text, StringComparison.Ordinal);
        Assert.Contains("Alpha", calls[1].Text, StringComparison.Ordinal);
        Assert.Contains("Nummer 2", calls[2].Text, StringComparison.Ordinal);
        Assert.Contains("Beta", calls[2].Text, StringComparison.Ordinal);
        Assert.Contains("Alpha", calls[^1].Text, StringComparison.Ordinal);
        var evidenceEntries = trace.Entries
            .Where(static entry => entry.Message.StartsWith("catalog-selection event=", StringComparison.Ordinal))
            .ToArray();
        Assert.Collection(
            evidenceEntries,
            entry => Assert.Equal(
                "catalog-selection event=prompt_scheduled promptId=selection.announce promptSha256=" +
                ComputePromptSha256(string.Join(' ', calls.Take(4).Select(static call => call.Text))),
                entry.Message),
            entry => Assert.Equal(
                "catalog-selection event=candidates_matched candidateIds=[a]",
                entry.Message),
            entry => Assert.Equal(
                "catalog-selection event=candidate_chosen candidateId=a",
                entry.Message),
            entry => Assert.Equal(
                "catalog-selection event=prompt_scheduled promptId=selection.launch candidateId=a promptSha256=" +
                ComputePromptSha256(calls[^1].Text),
                entry.Message),
            entry => Assert.Equal(
                "catalog-selection event=selection_launch candidateId=a",
                entry.Message));
        Assert.All(evidenceEntries, entry => Assert.Equal("form-selection", entry.CorrelationId));
    }

    [Fact]
    public async Task ExecuteAsync_WhenFormNameHasNoMatch_EvidenceHashesUserDerivedPromptWithoutLeakingName()
    {
        const string secretName = "form-geheimnis-xqz-7391";
        var fixture = new FormSelectionDialogFixture();
        var trace = new RecordingSpeechAssistantTrace();
        await fixture.EnqueueUtterancesAsync((secretName, 95), ("eins", 95));
        var dialog = fixture.CreateDialog(trace: trace);

        var result = await dialog.ExecuteAsync(
            "de",
            "multi",
            "form-selection-privacy",
            Array.Empty<string>(),
            CancellationToken.None);

        Assert.False(result.WasCancelled);
        Assert.Equal("a", result.SelectedFormId);
        var userDerivedPrompt = Assert.Single(
            fixture.Tts.Calls,
            call => call.Text.Contains(secretName, StringComparison.Ordinal));
        var expectedDigest = ComputePromptSha256(userDerivedPrompt.Text);
        var evidenceEntries = trace.Entries
            .Where(static entry => entry.Message.StartsWith("catalog-selection event=", StringComparison.Ordinal))
            .ToArray();
        Assert.Contains(
            evidenceEntries,
            entry => entry.Message ==
                $"catalog-selection event=prompt_scheduled promptId=selection.listening promptSha256={expectedDigest}");
        Assert.All(trace.Entries, entry => Assert.DoesNotContain(secretName, entry.Message, StringComparison.Ordinal));
        Assert.All(
            evidenceEntries.Where(static entry => entry.Message.Contains("event=prompt_scheduled", StringComparison.Ordinal)),
            entry => Assert.DoesNotContain(" text=", entry.Message, StringComparison.Ordinal));
    }

    [Fact]
    public async Task ExecuteAsync_WhenUserCancelsDirectlyFromListening_TracesCancelledPromptFromAppliedTerminal()
    {
        var fixture = new FormSelectionDialogFixture();
        var trace = new RecordingSpeechAssistantTrace();
        await fixture.EnqueueUtterancesAsync(("abbrechen", 95));
        var dialog = fixture.CreateDialog(trace: trace);

        var result = await dialog.ExecuteAsync(
            "de",
            "multi",
            "form-direct-cancel",
            Array.Empty<string>(),
            CancellationToken.None);

        Assert.True(result.WasCancelled);
        Assert.Equal(DialogCancellationReason.UserCancelled, result.CancellationReason);
        var terminalPrompt = Assert.Single(
            fixture.Tts.Calls,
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
    public async Task ExecuteAsync_WhenMaxRetriesIsZero_FirstCaptureFailureTerminatesWithoutConstructionCrash()
    {
        var speechClient = new ScriptedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var trace = new RecordingSpeechAssistantTrace();
        var catalog = FormSelectionDialogTestCatalog.Create(
            new VoiceDialogSettings
            {
                ConfirmationPolicy = ConfirmationPolicy.Never,
                MaxRetries = 0
            });
        await speechClient.Script.EnqueueRecordStepAsync(
            _ => Task.FromException<CapturedSpeechAudio>(
                new OperationCanceledException("Synthetic capture interruption.")));
        var turnRunner = FormSelectionDialogFixture.CreateTurnRunner(speechClient, speechClient, speechClient, tts);
        var dialog = FormSelectionDialogFixture.CreateDialog(catalog, turnRunner, new UserLanguageState(), trace);

        var result = await dialog.ExecuteAsync("de", "multi", [], CancellationToken.None);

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

    private static string ComputePromptSha256(string text)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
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
        var turnRunner = FormSelectionDialogFixture.CreateTurnRunner(
            new QueuedSpeechInputClient(),
            new QueuedSpeechInputClient(),
            new QueuedSpeechInputClient(),
            new RecordingTextToSpeechPlayer());

        return FormSelectionDialogFixture.CreateDialog(catalog, turnRunner, new UserLanguageState());
    }
}

using System.Security.Cryptography;
using System.Text;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal sealed class FormSelectionDialogFixture()
    : SelectionDialogSpeechFixture<QueuedSpeechInputClient>(new())
{
    internal async Task<FormSelectionDialogResult> RunListeningAsync(
        (string Text, int? ConfidencePercent)[] utterances,
        FormsCatalog? catalog = null)
    {
        var dialog = await CreateListeningDialogAsync(utterances, catalog);
        return await dialog.ExecuteAsync("de", "multi", Array.Empty<string>(), CancellationToken.None);
    }

    internal Task<FormSelectionDialogResult> RunNumberOneConfirmationAsync(int? selectionConfidence)
        => RunListeningAsync([("eins", selectionConfidence), ("ja", 95)]);

    internal async Task<FormSelectionDialogResult> RunTracedListeningAsync(
        (string Text, int? ConfidencePercent)[] utterances,
        string correlationId,
        RecordingSpeechAssistantTrace trace)
    {
        var dialog = await CreateListeningDialogAsync(utterances, trace: trace);
        return await dialog.ExecuteAsync("de", "multi", correlationId, Array.Empty<string>(), CancellationToken.None);
    }

    private async Task<FormSelectionDialog> CreateListeningDialogAsync(
        (string Text, int? ConfidencePercent)[] utterances,
        FormsCatalog? catalog = null,
        ISpeechAssistantTrace? trace = null)
    {
        await SelectionDialogTestSpeech.EnqueueUtterancesAsync(SpeechClient, utterances);
        return CreateDialog(catalog ?? FormSelectionDialogTestCatalog.Create(), CreateTurnRunner(), LanguageState, trace);
    }

    internal static FormSelectionDialog CreateDialog(
        FormsCatalog catalog,
        SelectionDialogSpeechTurnRunner turnRunner,
        UserLanguageState languageState,
        ISpeechAssistantTrace? trace = null)
        => new(
            turnRunner,
            new FixedFormsCatalogDataClient(catalog),
            CatalogIntentParserFixtures.CreateParser(),
            new FormSelectionMatcher(),
            languageState,
            trace ?? NullSpeechAssistantTrace.Instance);

    internal static void AssertFormSelected(string formId, FormSelectionDialogResult result)
    {
        Assert.False(result.WasCancelled);
        Assert.Equal(formId, result.SelectedFormId);
    }
}

internal class SelectionDialogSpeechFixture<TSpeechClient>(TSpeechClient speechClient)
    where TSpeechClient : ISpeechInputClient, IModeAwareSpeechCaptureClient
{
    internal TSpeechClient SpeechClient { get; } = speechClient;

    internal RecordingTextToSpeechPlayer Tts { get; } = new();

    internal UserLanguageState LanguageState { get; } = new();

    internal SelectionDialogSpeechTurnRunner CreateTurnRunner()
        => SelectionDialogTestSpeech.CreateTurnRunner(SpeechClient, SpeechClient, SpeechClient, Tts);
}

internal static class SelectionDialogScenarioAssertions
{
    internal static void AssertSpeechTurns(QueuedSpeechInputClient speechClient, int count)
    {
        Assert.Equal(count, speechClient.RecordCallCount);
        Assert.Equal(count, speechClient.SpeechToTextCallCount);
    }

    internal static void AssertUnrecognizedRetry(QueuedSpeechInputClient speechClient, RecordingTextToSpeechPlayer tts)
    {
        Assert.Equal(2, speechClient.RecordCallCount);
        Assert.Contains(
            tts.Calls,
            call => call.Text.Contains("Das habe ich nicht verstanden", StringComparison.Ordinal));
    }
}

internal static class SelectionDialogEvidence
{
    internal static void AssertLaunch(
        RecordingSpeechAssistantTrace trace,
        string correlationId,
        string candidateId,
        string announcement,
        string launch)
    {
        var evidenceEntries = trace.Entries
            .Where(static entry => entry.Message.StartsWith("catalog-selection event=", StringComparison.Ordinal))
            .ToArray();
        Assert.Collection(
            evidenceEntries,
            entry => Assert.Equal(
                "catalog-selection event=prompt_scheduled promptId=selection.announce promptSha256=" +
                ComputePromptSha256(announcement),
                entry.Message),
            entry => Assert.Equal(
                $"catalog-selection event=candidates_matched candidateIds=[{candidateId}]",
                entry.Message),
            entry => Assert.Equal(
                $"catalog-selection event=candidate_chosen candidateId={candidateId}",
                entry.Message),
            entry => Assert.Equal(
                $"catalog-selection event=prompt_scheduled promptId=selection.launch candidateId={candidateId} promptSha256=" +
                ComputePromptSha256(launch),
                entry.Message),
            entry => Assert.Equal(
                $"catalog-selection event=selection_launch candidateId={candidateId}",
                entry.Message));
        Assert.All(evidenceEntries, entry => Assert.Equal(correlationId, entry.CorrelationId));
    }

    internal static void AssertPrivateListeningPrompt(
        RecordingSpeechAssistantTrace trace,
        RecordingTextToSpeechPlayer tts,
        string userInput)
    {
        var userDerivedPrompt = Assert.Single(
            tts.Calls,
            call => call.Text.Contains(userInput, StringComparison.Ordinal));
        var expectedDigest = ComputePromptSha256(userDerivedPrompt.Text);
        var evidenceEntries = trace.Entries
            .Where(static entry => entry.Message.StartsWith("catalog-selection event=", StringComparison.Ordinal))
            .ToArray();
        Assert.Contains(
            evidenceEntries,
            entry => entry.Message ==
                $"catalog-selection event=prompt_scheduled promptId=selection.listening promptSha256={expectedDigest}");
        Assert.All(trace.Entries, entry => Assert.DoesNotContain(userInput, entry.Message, StringComparison.Ordinal));
        Assert.All(
            evidenceEntries.Where(static entry => entry.Message.Contains("event=prompt_scheduled", StringComparison.Ordinal)),
            entry => Assert.DoesNotContain(" text=", entry.Message, StringComparison.Ordinal));
    }

    internal static void AssertCancelledPrompt(
        RecordingSpeechAssistantTrace trace,
        RecordingTextToSpeechPlayer tts,
        string expectedText)
        => AssertCancelledPrompt(trace, FindPromptDigest(tts, expectedText));

    internal static void AssertCancelledPromptReplacesListening(
        RecordingSpeechAssistantTrace trace,
        RecordingTextToSpeechPlayer tts,
        string expectedText)
    {
        var digest = FindPromptDigest(tts, expectedText);
        AssertCancelledPrompt(trace, digest);
        Assert.DoesNotContain(
            trace.Entries,
            entry => entry.Message ==
                $"catalog-selection event=prompt_scheduled promptId=selection.listening promptSha256={digest}");
    }

    private static void AssertCancelledPrompt(RecordingSpeechAssistantTrace trace, string digest)
        => Assert.Contains(
            trace.Entries,
            entry => entry.Message ==
                $"catalog-selection event=prompt_scheduled promptId=selection.cancelled promptSha256={digest}");

    private static string FindPromptDigest(RecordingTextToSpeechPlayer tts, string expectedText)
    {
        var prompt = Assert.Single(tts.Calls, call => call.Text.Contains(expectedText, StringComparison.Ordinal));
        return ComputePromptSha256(prompt.Text);
    }

    private static string ComputePromptSha256(string text)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
}

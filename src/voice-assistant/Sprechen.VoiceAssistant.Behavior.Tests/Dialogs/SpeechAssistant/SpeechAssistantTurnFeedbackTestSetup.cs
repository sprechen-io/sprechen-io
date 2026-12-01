using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.VoiceAssistant.Behavior.Tests.TestDoubles;

namespace Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant;

internal sealed class SpeechAssistantTurnFeedbackTestSetup
{
    internal const string AppCancelledText = "Anwendungsauswahl abgebrochen.";
    internal const string UnrecognizedPromptText = "Das habe ich nicht verstanden. Bitte noch einmal.";

    private readonly SpeechAssistantEndToEndFixture fixture = new();
    private readonly RecordingEarconPlayer earconPlayer;
    private readonly Func<IReadOnlyList<string>> readFeedback;

    internal SpeechAssistantTurnFeedbackTestSetup()
    {
        Harness = new SpeechAssistantSelectionEndToEndHarness(fixture);
        (TextToSpeechPlayer, earconPlayer, readFeedback) = fixture.CreateFeedbackRecorders();
    }

    internal SpeechAssistantSelectionEndToEndHarness Harness { get; }
    internal RecordingTextToSpeechPlayer TextToSpeechPlayer { get; }

    internal Task WaitForSpokenFragmentAsync(string fragment, TimeSpan timeout)
        => fixture.WaitForSpokenFragmentAsync(TextToSpeechPlayer, fragment, timeout);

    internal async Task AssertSpokenFeedbackAfterAsync(
        string precedingFragment, string expectedFragment, TimeSpan timeout, string windowName)
    {
        await WaitForSpokenFragmentAsync(precedingFragment, timeout);
        await fixture.AssertSpokenFeedbackAfterAsync(TextToSpeechPlayer, readFeedback, expectedFragment, timeout, windowName);
    }

    internal async Task<SpeechAssistantService> StartCatalogAssistantAsync(
        int recordingCount,
        params (string Text, int? ConfidencePercent)[] transcripts)
    {
        var context = CreateCatalogContext();
        await Harness.EnqueueSessionEntryAndUtterancesAsync(recordingCount, transcripts);
        return await SpeechAssistantEndToEndFixture.StartAssistantAsync(context);
    }

    internal SpeechAssistantContext CreateCatalogContext()
    {
        var catalog = SpeechAssistantPostWakeTestCatalog.CreateTurnFeedbackCatalog(AppCancelledText, UnrecognizedPromptText);
        return Harness.CreateCatalogContext(catalog, TextToSpeechPlayer, earconPlayer);
    }

    internal SpeechAssistantContext CreateFormSelectionContext(
        string applicationId,
        params (string FormId, string DisplayName)[] forms)
    {
        var catalog = fixture.CreateMultiFormCatalog(applicationId, "de", new VoiceDialogSettings(), forms);
        var formSelectionDialog = FormSelectionDialogTestFactory.Create(
            new FormSelectionDialogTestSpeech(Harness.InteractionSignals, Harness.SpeechInputClient, TextToSpeechPlayer),
            new FixedFormsCatalogDataClient(catalog),
            SpeechAssistantSelectionEndToEndHarness.CreateCatalogIntentParser(),
            new FormSelectionMatcher(),
            Harness.UserLanguageState);

        return Harness.CreateContext(
            TextToSpeechPlayer,
            earconPlayer,
            new FixedFormsCatalogDialog(applicationId, "Test Application", forms.Length, forms[0].FormId),
            formSelectionDialog);
    }
}

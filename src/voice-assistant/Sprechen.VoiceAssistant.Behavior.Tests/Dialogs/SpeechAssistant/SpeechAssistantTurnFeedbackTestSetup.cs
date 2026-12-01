using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.VoiceAssistant.Behavior.Tests.TestDoubles;

namespace Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant;

internal sealed class SpeechAssistantTurnFeedbackTestSetup
{
    internal const string AppCancelledText = "Anwendungsauswahl abgebrochen.";
    internal const string UnrecognizedPromptText = "Das habe ich nicht verstanden. Bitte noch einmal.";

    private readonly SpeechAssistantEndToEndFixture fixture;

    internal SpeechAssistantTurnFeedbackTestSetup(SpeechAssistantEndToEndFixture fixture)
    {
        this.fixture = fixture;
        Harness = new SpeechAssistantSelectionEndToEndHarness(fixture);
        Recorders = fixture.CreateFeedbackRecorders();
    }

    internal SpeechAssistantSelectionEndToEndHarness Harness { get; }
    internal (RecordingTextToSpeechPlayer TextToSpeechPlayer, RecordingEarconPlayer EarconPlayer,
        Func<IReadOnlyList<string>> ReadFeedback) Recorders { get; }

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
        return Harness.CreateCatalogContext(catalog, Recorders.TextToSpeechPlayer, Recorders.EarconPlayer);
    }

    internal SpeechAssistantContext CreateFormSelectionContext(
        string applicationId,
        params (string FormId, string DisplayName)[] forms)
    {
        var catalog = fixture.CreateMultiFormCatalog(applicationId, "de", new VoiceDialogSettings(), forms);
        var formSelectionDialog = FormSelectionDialogTestFactory.Create(
            new FormSelectionDialogTestSpeech(Harness.InteractionSignals, Harness.SpeechInputClient, Recorders.TextToSpeechPlayer),
            new FixedFormsCatalogDataClient(catalog),
            SpeechAssistantSelectionEndToEndHarness.CreateCatalogIntentParser(),
            new FormSelectionMatcher(),
            Harness.UserLanguageState);

        return Harness.CreateContext(
            Recorders.TextToSpeechPlayer,
            Recorders.EarconPlayer,
            new FixedFormsCatalogDialog(applicationId, "Test Application", forms.Length, forms[0].FormId),
            formSelectionDialog);
    }
}

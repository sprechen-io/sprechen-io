using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal sealed class FormSelectionDialogFixture
{
    internal QueuedSpeechInputClient SpeechClient { get; } = new();

    internal RecordingTextToSpeechPlayer Tts { get; } = new();

    internal UserLanguageState LanguageState { get; } = new();

    internal Task EnqueueUtterancesAsync(params (string Text, int? ConfidencePercent)[] utterances)
        => SelectionDialogTestSpeech.EnqueueUtterancesAsync(SpeechClient, utterances);

    internal FormSelectionDialog CreateDialog(FormsCatalog? catalog = null, ISpeechAssistantTrace? trace = null)
        => CreateDialog(
            catalog ?? FormSelectionDialogTestCatalog.Create(),
            CreateTurnRunner(SpeechClient, SpeechClient, SpeechClient, Tts),
            LanguageState,
            trace);

    internal static FormSelectionDialog CreateDialog(
        FormsCatalog catalog,
        SelectionDialogSpeechTurnRunner turnRunner,
        UserLanguageState languageState,
        ISpeechAssistantTrace? trace = null)
        => new(
            turnRunner,
            new FixedFormsCatalogDataClient(catalog),
            new FormsCatalogIntentParser(
                new FormsCatalogIntentMatcher(),
                CatalogIntentParserFixtures.LanguageTargets,
                CatalogIntentParserFixtures.LanguageCatalog),
            new FormSelectionMatcher(),
            languageState,
            trace ?? NullSpeechAssistantTrace.Instance);

    internal static SelectionDialogSpeechTurnRunner CreateTurnRunner(
        ISpeechCaptureClient captureClient,
        IModeAwareSpeechCaptureClient modeAwareCaptureClient,
        ISpeechRecognitionClient recognitionClient,
        RecordingTextToSpeechPlayer tts)
        => SelectionDialogTestSpeech.CreateTurnRunner(captureClient, modeAwareCaptureClient, recognitionClient, tts);
}

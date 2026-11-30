using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal sealed class FormsCatalogDialogFixture<TSpeechClient>(TSpeechClient speechClient)
    where TSpeechClient : ISpeechInputClient, IModeAwareSpeechCaptureClient
{
    internal TSpeechClient SpeechClient { get; } = speechClient;

    internal RecordingTextToSpeechPlayer Tts { get; } = new();

    internal UserLanguageState LanguageState { get; } = new();

    internal FormsCatalogDialog CreateDialog(FormsCatalog catalog, ISpeechAssistantTrace? trace = null)
        => CreateDialog(new FixedFormsCatalogDataClient(catalog), trace);

    internal FormsCatalogDialog CreateDialog(IFormsCatalogDataClient catalogClient, ISpeechAssistantTrace? trace = null)
        => new(
            SelectionDialogTestSpeech.CreateTurnRunner(SpeechClient, SpeechClient, SpeechClient, Tts),
            catalogClient,
            new FormsCatalogIntentParser(
                new FormsCatalogIntentMatcher(),
                CatalogIntentParserFixtures.LanguageTargets,
                CatalogIntentParserFixtures.LanguageCatalog),
            new FormsCatalogLanguageChangeWorkflow(
                new UserLanguageSettingsWorkflow(
                    LanguageState,
                    Mock.Of<IUserLanguageSettingsStore>(),
                    new SettingsVoiceLanguageResolver()),
                new LanguageChangeTargetResolver(VoiceInterfaceLanguageCatalog.CreateDefault())),
            LanguageState,
            trace ?? NullSpeechAssistantTrace.Instance);
}

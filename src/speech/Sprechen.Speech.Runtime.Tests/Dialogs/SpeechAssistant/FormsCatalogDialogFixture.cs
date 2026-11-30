using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormsCatalogDialogTestCatalog;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal sealed class FormsCatalogDialogFixture()
    : FormsCatalogDialogFixture<QueuedSpeechInputClient>(new())
{
    internal async Task<FormsCatalogDialog> CreateListeningDialogAsync(
        FormsCatalog catalog,
        (string Text, int? ConfidencePercent)[] utterances,
        ISpeechAssistantTrace? trace = null)
    {
        await SelectionDialogTestSpeech.EnqueueUtterancesAsync(SpeechClient, utterances);
        return CreateDialog(catalog, trace);
    }

    internal Task<FormsCatalogDialog> CreateAlphaBetaListeningDialogAsync(
        ConfirmationPolicy confirmationPolicy,
        (string Text, int? ConfidencePercent)[] utterances,
        ISpeechAssistantTrace? trace = null)
        => CreateListeningDialogAsync(
            CreateAlphaBetaCatalog(new VoiceDialogSettings { ConfirmationPolicy = confirmationPolicy }),
            utterances,
            trace);

    internal Task<FormsCatalogDialog> CreateAlphaBetaConfirmationDialogAsync(
        ConfirmationPolicy confirmationPolicy,
        (string Text, int? ConfidencePercent) selection)
        => CreateAlphaBetaListeningDialogAsync(confirmationPolicy, [selection, ("ja", 95)]);

    internal Task<FormsCatalogDialog> CreateLanguageChangeDialogAsync(
        (string Text, int? ConfidencePercent) decision,
        (string Text, int? ConfidencePercent) nextSelection,
        ISpeechAssistantTrace? trace = null)
    {
        LanguageState.SetSelectedIsoCode("de");
        var catalog = CreateAlphaBetaCatalog(
            new VoiceDialogSettings { ConfirmationPolicy = ConfirmationPolicy.Never },
            supportedLanguages: ["de", "en"]);

        return CreateListeningDialogAsync(catalog, [("sprache wechseln", 95), ("englisch", 95), decision, nextSelection], trace);
    }

    internal void AssertAlphaConfirmationThenLaunch()
    {
        var calls = Tts.Calls.ToArray();
        Assert.Equal(6, calls.Length);
        Assert.Contains("Alpha", calls[^2].Text, StringComparison.Ordinal);
        Assert.Contains("Ist das richtig", calls[^2].Text, StringComparison.Ordinal);
        Assert.Contains("Alpha", calls[^1].Text, StringComparison.Ordinal);
    }

    internal void AssertAlphaOfferedAsNumberOne()
        => Assert.Contains(
            Tts.Calls,
            call => call.Text.Contains("Nummer 1", StringComparison.Ordinal)
                && call.Text.Contains("Alpha", StringComparison.Ordinal));

    internal static void AssertApplicationSelected(string applicationId, FormsCatalogDialogResult result)
    {
        Assert.False(result.WasCancelled);
        Assert.Equal(applicationId, result.SelectedApplicationId);
    }
}

internal class FormsCatalogDialogFixture<TSpeechClient>(TSpeechClient speechClient)
    : SelectionDialogSpeechFixture<TSpeechClient>(speechClient)
    where TSpeechClient : ISpeechInputClient, IModeAwareSpeechCaptureClient
{
    internal FormsCatalogDialog CreateDialog(FormsCatalog catalog, ISpeechAssistantTrace? trace = null)
        => CreateDialog(new FixedFormsCatalogDataClient(catalog), trace);

    internal FormsCatalogDialog CreateDialog(IFormsCatalogDataClient catalogClient, ISpeechAssistantTrace? trace = null)
        => new(
            CreateTurnRunner(),
            catalogClient,
            CatalogIntentParserFixtures.CreateParser(),
            new FormsCatalogLanguageChangeWorkflow(
                new UserLanguageSettingsWorkflow(
                    LanguageState,
                    Mock.Of<IUserLanguageSettingsStore>(),
                    new SettingsVoiceLanguageResolver()),
                new LanguageChangeTargetResolver(VoiceInterfaceLanguageCatalog.CreateDefault())),
            LanguageState,
            trace ?? NullSpeechAssistantTrace.Instance);
}

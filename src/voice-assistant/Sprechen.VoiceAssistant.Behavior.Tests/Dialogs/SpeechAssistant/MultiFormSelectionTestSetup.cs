using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.VoiceAssistant.Behavior.Tests.TestDoubles;

namespace Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant;

internal static class MultiFormSelectionTestSetup
{
    internal static SpeechAssistantService Create(
        SpeechAssistantEndToEndFixture fixture,
        UserLanguageState userLanguageState,
        QueuedSpeechInputClient speechInputClient,
        RecordingTextToSpeechPlayer textToSpeechPlayer,
        string catalogLanguage,
        params (string FormId, string DisplayName)[] forms)
    {
        const string applicationId = "test-app";
        var catalog = fixture.CreateMultiFormCatalog(applicationId, catalogLanguage, new VoiceDialogSettings(), forms);
        var messageBus = new ClientMessageBus(new RecordingLogger<ClientMessageBus>());
        var interactionSignals = new ClientMessageBusSpeechInteractionSignals(messageBus);

        var formSelectionDialog = FormSelectionDialogTestFactory.Create(
            new FormSelectionDialogTestSpeech(
                interactionSignals,
                speechInputClient,
                textToSpeechPlayer),
            new FixedFormsCatalogDataClient(catalog),
            new FormsCatalogIntentParser(new FormsCatalogIntentMatcher(), CatalogIntentParserFixtures.LanguageTargets, CatalogIntentParserFixtures.LanguageCatalog),
            new FormSelectionMatcher(),
            userLanguageState);

        var assistantContext = SpeechAssistantContextTestFactory.Create(
            interactionSignals,
            SpeechAssistantContextTestFactory.CreateSetup(userLanguageState),
            new(speechInputClient),
            new(textToSpeechPlayer, new NoOpEarconPlayer()),
            new FixedWakeWordProvider(["Okay"]),
            SpeechAssistantContextTestFactory.CreateDialogs(
                new FixedFormsCatalogDialog(applicationId, "Test Application", forms.Length, forms[0].FormId),
                formSelectionDialog,
                new EchoVoiceCommandDialog(speechInputClient, textToSpeechPlayer)),
            new RecordingLogger<SpeechAssistantService>());

        return new SpeechAssistantService(assistantContext);
    }
}

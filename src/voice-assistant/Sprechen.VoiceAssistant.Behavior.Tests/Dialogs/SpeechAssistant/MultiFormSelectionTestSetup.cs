using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.VoiceAssistant.Behavior.Tests.TestDoubles;

namespace Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant;

internal sealed class MultiFormSelectionTestSetup
{
    private static readonly TimeSpan EndToEndTimeout = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan SimulatedUserResponseDelay = TimeSpan.FromMilliseconds(50);

    private readonly SpeechAssistantEndToEndFixture fixture;
    private readonly string catalogLanguage;

    internal MultiFormSelectionTestSetup(
        SpeechAssistantEndToEndFixture fixture,
        string catalogLanguage,
        PolitenessLevel? initialPoliteness = null)
    {
        this.fixture = fixture;
        this.catalogLanguage = catalogLanguage;
        UserLanguageState.SetSelectedIsoCode(catalogLanguage);
        if (initialPoliteness is { } politeness)
        {
            UserLanguageState.SetSelectedPolitenessLevel(politeness);
        }
    }

    internal QueuedSpeechInputClient SpeechInputClient { get; } = new(SimulatedUserResponseDelay);
    internal RecordingTextToSpeechPlayer TextToSpeechPlayer { get; } = new();
    internal UserLanguageState UserLanguageState { get; } = new();

    internal async Task EnqueueSessionEntryAndUtterancesAsync(
        int recordingCount,
        params (string Text, int? ConfidencePercent)[] transcripts)
    {
        await fixture.EnqueueKeptSessionEntryLanguageAsync(SpeechInputClient, UserLanguageState);
        await fixture.EnqueueUtterancesAsync(SpeechInputClient, recordingCount, transcripts);
    }

    internal Task WaitForEchoAsync(string text)
        => fixture.WaitForSpokenAsync(TextToSpeechPlayer, text, EndToEndTimeout, catalogLanguage);

    internal SpeechAssistantService CreateAssistant(params (string FormId, string DisplayName)[] forms)
    {
        const string applicationId = "test-app";
        var catalog = fixture.CreateMultiFormCatalog(applicationId, catalogLanguage, new VoiceDialogSettings(), forms);
        var messageBus = new ClientMessageBus(new RecordingLogger<ClientMessageBus>());
        var interactionSignals = new ClientMessageBusSpeechInteractionSignals(messageBus);

        var formSelectionDialog = FormSelectionDialogTestFactory.Create(
            new FormSelectionDialogTestSpeech(
                interactionSignals,
                SpeechInputClient,
                TextToSpeechPlayer),
            new FixedFormsCatalogDataClient(catalog),
            CatalogIntentParserFixtures.CreateParser(),
            new FormSelectionMatcher(),
            UserLanguageState);

        var assistantContext = SpeechAssistantContextTestFactory.Create(
            interactionSignals,
            SpeechAssistantContextTestFactory.CreateSetup(UserLanguageState),
            new(SpeechInputClient),
            new(TextToSpeechPlayer, new NoOpEarconPlayer()),
            new FixedWakeWordProvider(["Okay"]),
            SpeechAssistantContextTestFactory.CreateDialogs(
                new FixedFormsCatalogDialog(applicationId, "Test Application", forms.Length, forms[0].FormId),
                formSelectionDialog,
                new EchoVoiceCommandDialog(SpeechInputClient, TextToSpeechPlayer)),
            new RecordingLogger<SpeechAssistantService>());

        return new SpeechAssistantService(assistantContext);
    }
}

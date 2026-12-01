using Microsoft.Extensions.Logging.Abstractions;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant;

internal sealed class SpeechAssistantCatalogAmbiguityTestInteraction
{
    internal static readonly TimeSpan EndToEndTimeout = TimeSpan.FromSeconds(10);
    internal static readonly TimeSpan SimulatedUserResponseDelay = TimeSpan.FromMilliseconds(25);

    private readonly SpeechAssistantEndToEndFixture fixture;
    private readonly FixedFormsCatalogDataClient catalogClient;
    private readonly ClientMessageBusSpeechInteractionSignals interactionSignals;
    private readonly QueuedSpeechInputClient speechInputClient = new(SimulatedUserResponseDelay);
    private readonly UserLanguageState userLanguageState;

    internal SpeechAssistantCatalogAmbiguityTestInteraction(SpeechAssistantEndToEndFixture fixture, FormsCatalog catalog)
    {
        this.fixture = fixture;
        catalogClient = new FixedFormsCatalogDataClient(catalog);
        var messageBus = new ClientMessageBus(NullLogger<ClientMessageBus>.Instance);
        interactionSignals = new ClientMessageBusSpeechInteractionSignals(messageBus);
        userLanguageState = CreateGermanUserLanguageState();
    }

    internal static UserLanguageState CreateGermanUserLanguageState()
    {
        var state = new UserLanguageState();
        state.SetSelectedIsoCode("de");
        state.SetSelectedPolitenessLevel(PolitenessLevel.Formal);
        return state;
    }

    internal RecordingTextToSpeechPlayer TextToSpeechPlayer { get; } = new();

    internal async Task<FormsCatalogDialogResult> RunDialogAsync(
        string correlationId,
        int recordingCount,
        params (string Text, int? ConfidencePercent)[] transcripts)
    {
        var dialog = CreateCatalogDialog();
        await fixture.EnqueueUtterancesAsync(speechInputClient, recordingCount, transcripts);

        using var cts = new CancellationTokenSource(EndToEndTimeout);
        return await dialog.ExecuteAsync("de", correlationId, cts.Token);
    }

    internal async Task<SpeechAssistantService> StartWorkflowAsync(
        int recordingCount,
        params (string Text, int? ConfidencePercent)[] transcripts)
    {
        // Die vorbereitete Zustimmung behält beim vorgeschalteten Spracheinstieg Deutsch bereits im ersten Angebot.
        await fixture.EnqueueKeptSessionEntryLanguageAsync(speechInputClient, userLanguageState);
        await fixture.EnqueueUtterancesAsync(speechInputClient, recordingCount, transcripts);

        var catalogDialog = CreateCatalogDialog();
        var context = SpeechAssistantContextTestFactory.Create(
            interactionSignals,
            SpeechAssistantContextTestFactory.CreateSetup(userLanguageState, catalogClient),
            new(speechInputClient),
            new(TextToSpeechPlayer, new NoOpEarconPlayer()),
            new FixedWakeWordProvider(["Okay"]),
            SpeechAssistantContextTestFactory.CreateDialogs(
                catalogDialog,
                new FixedFormSelectionDialog("main-form"),
                new EchoVoiceCommandDialog(speechInputClient, TextToSpeechPlayer)),
            NullLogger<SpeechAssistantService>.Instance);

        return await SpeechAssistantEndToEndFixture.StartAssistantAsync(context);
    }

    private FormsCatalogDialog CreateCatalogDialog() => FormsCatalogDialogTestFactory.Create(
        interactionSignals,
        speechInputClient,
        TextToSpeechPlayer,
        catalogClient,
        userLanguageState);
}

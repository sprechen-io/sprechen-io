using Microsoft.Extensions.Logging.Abstractions;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.VoiceAssistant.Behavior.Tests.TestDoubles;

namespace Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant;

internal sealed class SpeechAssistantConfidenceRecoveryScenario
{
    private readonly SpeechAssistantEndToEndFixture fixture = new();
    private readonly ClientMessageBusSpeechInteractionSignals interactionSignals;
    private readonly UserLanguageState userLanguageState = new();
    private readonly RecordingTextToSpeechPlayer textToSpeechPlayer = new();

    internal SpeechAssistantConfidenceRecoveryScenario()
    {
        var messageBus = new ClientMessageBus(NullLogger<ClientMessageBus>.Instance);
        interactionSignals = new ClientMessageBusSpeechInteractionSignals(messageBus);
        userLanguageState.SetSelectedIsoCode("de");
        userLanguageState.SetSelectedPolitenessLevel(PolitenessLevel.Formal);
    }

    internal QueuedSpeechInputClient SpeechInputClient { get; } = new(TimeSpan.FromMilliseconds(25));

    internal FormsCatalogDialog CreateApplicationDialog(FormsCatalog catalog)
    {
        return FormsCatalogDialogTestFactory.Create(
            interactionSignals,
            SpeechInputClient,
            textToSpeechPlayer,
            new FixedFormsCatalogDataClient(catalog),
            SpeechAssistantSelectionEndToEndHarness.CreateCatalogIntentParser(),
            userLanguageState);
    }

    internal FormSelectionDialog CreateFormDialog(
        string applicationId,
        params (string FormId, string DisplayName)[] forms)
    {
        var catalog = fixture.CreateMultiFormCatalog(
            applicationId,
            "de",
            CreateVoiceDialogSettings(ConfirmationPolicy.Always),
            forms);

        return FormSelectionDialogTestFactory.Create(
            new FormSelectionDialogTestSpeech(
                interactionSignals,
                SpeechInputClient,
                textToSpeechPlayer),
            new FixedFormsCatalogDataClient(catalog),
            SpeechAssistantSelectionEndToEndHarness.CreateCatalogIntentParser(),
            new FormSelectionMatcher(),
            userLanguageState);
    }

    internal async Task EnqueueUtterancesAsync(params (string Text, int? ConfidencePercent)[] utterances)
    {
        await fixture.EnqueueUtterancesAsync(SpeechInputClient, utterances.Length);
        foreach (var (text, confidencePercent) in utterances)
        {
            SpeechInputClient.Queue.EnqueueTranscript(text, confidencePercent);
        }
    }

    internal string[] ReadSpokenPrompts()
        => textToSpeechPlayer.Calls.Select(call => call.Text).ToArray();

    internal static VoiceDialogSettings CreateVoiceDialogSettings(ConfirmationPolicy confirmationPolicy)
    {
        return new VoiceDialogSettings
        {
            ConfirmationPolicy = confirmationPolicy,
            MaxRetries = 3,
            PauseBetweenItemsMs = 0,
            SttMinConfidenceToAccept = 85,
            SttMinConfidenceToConfirm = 65
        };
    }
}

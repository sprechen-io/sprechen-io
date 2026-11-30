using Microsoft.Extensions.Logging.Abstractions;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.VoiceAssistant.Behavior.Tests.TestDoubles;

namespace Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant;

internal sealed class SpeechAssistantConfidenceRecoveryScenario
{
    private static readonly TimeSpan EndToEndTimeout = TimeSpan.FromSeconds(10);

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

    internal async Task<FormsCatalogDialogResult> RunApplicationSelectionAsync(
        FormsCatalog catalog,
        string interactionId,
        params (string Text, int? ConfidencePercent)[] utterances)
    {
        var dialog = CreateApplicationDialog(catalog);
        await EnqueueUtterancesAsync(utterances);

        using var cts = new CancellationTokenSource(EndToEndTimeout);
        return await dialog.ExecuteAsync("de", interactionId, cts.Token);
    }

    internal async Task<FormSelectionDialogResult> RunFormSelectionAsync(
        string applicationId,
        (string FormId, string DisplayName)[] forms,
        string interactionId,
        params (string Text, int? ConfidencePercent)[] utterances)
    {
        var dialog = CreateFormDialog(applicationId, forms);
        await EnqueueUtterancesAsync(utterances);

        using var cts = new CancellationTokenSource(EndToEndTimeout);
        return await dialog.ExecuteAsync("de", applicationId, interactionId, [], cts.Token);
    }

    internal static (string Text, int? ConfidencePercent)[] BoundYes(
        string selection, int confirmationConfidence)
        => [(selection, 88), ("ja", confirmationConfidence)];

    internal static (string Text, int? ConfidencePercent)[] ConflictingAuthorization(
        string selection, string conflictingUtterance)
        =>
        [
            (selection, 88),
            ("ja", 64),
            (conflictingUtterance, 100),
            (selection, 88),
            ("ja", 68)
        ];

    internal static (string Text, int? ConfidencePercent)[] CapturedEmptyConfirmation(string selection)
        =>
        [
            (selection, 88),
            (string.Empty, null),
            (string.Empty, null),
            (string.Empty, null),
            ("ja", 68)
        ];

    internal static (string Text, int? ConfidencePercent)[] ExactAuthorizationAtThreshold(
        string selection, string authorization)
        =>
        [
            (selection, 88),
            ("ja", 64),
            (authorization, 64),
            (selection, 88),
            ("ja", 64),
            (authorization, 65)
        ];

    internal static (string Text, int? ConfidencePercent)[] MissingConfirmationConfidenceTwice(
        string selection, int selectionConfidence)
        => [(selection, selectionConfidence), ("ja", null), ("ja", null)];

    internal static (string Text, int? ConfidencePercent)[] BareLowConfidenceYesAcrossFreshCandidates(
        string selection)
        =>
        [
            (selection, 88),
            ("ja", 64),
            ("ja", 64),
            (selection, 88),
            ("ja", 64),
            ("ja", 64)
        ];

    private FormsCatalogDialog CreateApplicationDialog(FormsCatalog catalog)
    {
        return FormsCatalogDialogTestFactory.Create(
            interactionSignals,
            SpeechInputClient,
            textToSpeechPlayer,
            new FixedFormsCatalogDataClient(catalog),
            SpeechAssistantSelectionEndToEndHarness.CreateCatalogIntentParser(),
            userLanguageState);
    }

    private FormSelectionDialog CreateFormDialog(
        string applicationId,
        (string FormId, string DisplayName)[] forms)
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

    private async Task EnqueueUtterancesAsync((string Text, int? ConfidencePercent)[] utterances)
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

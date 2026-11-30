using Microsoft.Extensions.Logging.Abstractions;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.VoiceAssistant.Behavior.Tests.TestDoubles;

namespace Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft Katalogauswahl und Hilfe nach einer Aktivierung mit oder ohne angehängten Befehl.
/// Die Tests verwenden den produktiven Katalogdialog mit simulierten Ein- und Ausgabediensten.
/// Geprüft werden die erzeugten Ausgabeaufrufe und ihre Reihenfolge.
/// </summary>
[Collection(SpeechAssistantEndToEndTestCollection.Name)]
public sealed class SpeechAssistantPostWakeEndToEndTests
{
    private const string GenericInvitation = "Wie kann ich helfen?";

    private static readonly TimeSpan EndToEndTimeout = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan SimulatedUserResponseDelay = TimeSpan.FromMilliseconds(50);

    [Fact]
    public async Task Workflow_WhenLeadingWakeActivationRepeats_AnnouncesWithoutPrematureReadyCue()
    {
        var fixture = new SpeechAssistantEndToEndFixture();
        var messageBus = new ClientMessageBus(NullLogger<ClientMessageBus>.Instance);
        var interactionSignals = new ClientMessageBusSpeechInteractionSignals(messageBus);
        var speechInputClient = new QueuedSpeechInputClient(SimulatedUserResponseDelay);
        var recorders = fixture.CreateFeedbackRecorders();
        var textToSpeechPlayer = recorders.TextToSpeechPlayer;
        var earconPlayer = recorders.EarconPlayer;
        var userLanguageState = new UserLanguageState();
        userLanguageState.SetSelectedIsoCode("de");
        userLanguageState.SetSelectedPolitenessLevel(PolitenessLevel.Formal);

        // Vor dem Aktivierungsdialog die vorgeschaltete Sprachauswahl vorbereiten.
        await fixture.EnqueueKeptSessionEntryLanguageAsync(speechInputClient, userLanguageState);
        await fixture.EnqueueUtterancesAsync(
            speechInputClient,
            4,
            ("Hey Alex. Okay Alex.", null), // Wiederholte Aktivierung ohne Befehl.
            ("Beispiel", 95), // Name der angekündigten Anwendung.
            ("hallo welt", null)); // Erste Testeingabe nach dem Start.

        var assistant = CreateAssistant(
            interactionSignals,
            speechInputClient,
            textToSpeechPlayer,
            earconPlayer,
            userLanguageState,
            ConfirmationPolicy.Never,
            wakeWordActivationForms: ["Okay Alex", "Hey Alex"]);

        await using var _ = assistant;

        await assistant.StartAsync(CancellationToken.None);

        try
        {
            await fixture.WaitUntilAsync(
                () => textToSpeechPlayer.Calls.Any(call => call.Text == "hallo welt" && call.LanguageCode == "de"),
                EndToEndTimeout);
        }
        catch (TimeoutException ex)
        {
            throw Describe("Repeated bare wake activation did not reach the voice command after announcing.", textToSpeechPlayer, ex);
        }

        // Die Katalogankündigung muss die Anwendung und die Möglichkeit zur Hilfe nennen.
        Assert.Contains(
            textToSpeechPlayer.Calls,
            call => call.LanguageCode == "de"
                && call.Text.Contains("Es gibt eine Anwendung: Beispiel", StringComparison.Ordinal)
                && call.Text.Contains("Hilfe", StringComparison.Ordinal));


        Assert.DoesNotContain(textToSpeechPlayer.Calls, call => call.Text == GenericInvitation);

        // Die wiederholte Aktivierung darf keine Nichtverstanden-Meldung auslösen.
        Assert.DoesNotContain(
            textToSpeechPlayer.Calls,
            call => call.Text.Contains("Das habe ich nicht verstanden", StringComparison.OrdinalIgnoreCase));

        var feedback = recorders.ReadFeedback().ToArray();
        Assert.Contains(
            feedback,
            static entry => entry.Contains("tts:de:Es gibt eine Anwendung: Beispiel", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Workflow_WhenRepeatedWakeIncludesHelp_RoutesOnlyHelpToTheCatalog()
    {
        var fixture = new SpeechAssistantEndToEndFixture();
        var messageBus = new ClientMessageBus(NullLogger<ClientMessageBus>.Instance);
        var interactionSignals = new ClientMessageBusSpeechInteractionSignals(messageBus);
        var speechInputClient = new QueuedSpeechInputClient(SimulatedUserResponseDelay);
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();
        var earconPlayer = new RecordingEarconPlayer();
        var userLanguageState = new UserLanguageState();
        userLanguageState.SetSelectedIsoCode("de");
        userLanguageState.SetSelectedPolitenessLevel(PolitenessLevel.Formal);

        // Vor dem Aktivierungsdialog die vorgeschaltete Sprachauswahl vorbereiten.
        await fixture.EnqueueKeptSessionEntryLanguageAsync(speechInputClient, userLanguageState);
        await fixture.EnqueueUtterancesAsync(
            speechInputClient,
            3,
            ("Hey Alex. Okay Alex. Hilfe", null), // Wiederholte Aktivierung mit angehängtem Hilfebefehl.
            ("abbrechen", null));

        var assistant = CreateAssistant(
            interactionSignals,
            speechInputClient,
            textToSpeechPlayer,
            earconPlayer,
            userLanguageState,
            ConfirmationPolicy.Never,
            wakeWordActivationForms: ["Okay Alex", "Hey Alex"]);

        await using var _ = assistant;

        await assistant.StartAsync(CancellationToken.None);

        try
        {
            await fixture.WaitUntilAsync(
                () => textToSpeechPlayer.Calls.Any(call => call.Text == SpeechAssistantPostWakeTestCatalog.HelpPrompt && call.LanguageCode == "de"),
                EndToEndTimeout);
        }
        catch (TimeoutException ex)
        {
            throw Describe("Repeated wake did not route only 'Hilfe' into the catalog.", textToSpeechPlayer, ex);
        }


        Assert.Contains(
            textToSpeechPlayer.Calls,
            call => call.LanguageCode == "de" && call.Text == SpeechAssistantPostWakeTestCatalog.HelpPrompt);
        Assert.DoesNotContain(textToSpeechPlayer.Calls, call => call.Text == GenericInvitation);
        Assert.DoesNotContain(
            textToSpeechPlayer.Calls,
            call => call.Text.Contains("Das habe ich nicht verstanden", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Workflow_WhenDeviceWakeOverrideEqualsApplicationName_RequiresSelectionAndKeepsRecoveryAvailable()
    {
        var fixture = new SpeechAssistantEndToEndFixture();
        var messageBus = new ClientMessageBus(NullLogger<ClientMessageBus>.Instance);
        var interactionSignals = new ClientMessageBusSpeechInteractionSignals(messageBus);
        var speechInputClient = new QueuedSpeechInputClient(SimulatedUserResponseDelay);
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();
        var earconPlayer = new RecordingEarconPlayer();
        var userLanguageState = new UserLanguageState();
        userLanguageState.SetSelectedIsoCode("de");
        userLanguageState.SetSelectedPolitenessLevel(PolitenessLevel.Formal);

        // Die Zustimmung zur Sprache wird vor dem Befehl zum Öffnen des Katalogs eingereiht.
        await fixture.EnqueueKeptSessionEntryLanguageAsync(speechInputClient, userLanguageState);
        await fixture.EnqueueUtterancesAsync(
            speechInputClient,
            5,
            ("Beispiel", null), // Abweichendes Aktivierungswort ohne Befehl.
            ("unbekannter katalogname", null),
            ("alle Anwendungen", null),
            ("eins", 95),
            ("hallo welt", null));

        var assistant = CreateAssistant(
            interactionSignals,
            speechInputClient,
            textToSpeechPlayer,
            earconPlayer,
            userLanguageState,
            ConfirmationPolicy.Never,
            wakeWordActivationForms: ["Beispiel"]);

        await using var _ = assistant;

        await assistant.StartAsync(CancellationToken.None);

        try
        {
            await fixture.WaitUntilAsync(
                () => textToSpeechPlayer.Calls.Any(call => call.Text == "hallo welt" && call.LanguageCode == "de"),
                EndToEndTimeout);
        }
        catch (TimeoutException ex)
        {
            throw Describe(
                "The colliding device wake override did not preserve list/number recovery.",
                textToSpeechPlayer,
                ex);
        }

        var spoken = textToSpeechPlayer.Calls.Select(call => call.Text).ToArray();
        var announcementIndex = Array.FindIndex(
            spoken,
            text => text.Contains("Es gibt eine Anwendung: Beispiel", StringComparison.Ordinal));
        var recoveryIndex = Array.FindIndex(
            spoken,
            text => text.Contains("unbekannter katalogname wurde nicht gefunden", StringComparison.Ordinal));
        var listIndex = Array.FindIndex(
            spoken,
            text => text.Contains("Verfügbare Anwendungen: 1", StringComparison.Ordinal));
        var launchIndex = Array.FindIndex(
            spoken,
            text => text.Contains("Starte Beispiel", StringComparison.Ordinal));

        Assert.True(announcementIndex >= 0, "A bare colliding wake override must enter the catalog announcement.");
        Assert.True(recoveryIndex > announcementIndex, "An unknown selection must produce spoken recovery.");
        Assert.True(listIndex > recoveryIndex, "The list command must remain reachable after recovery.");
        Assert.True(launchIndex > listIndex, "The application may launch only after explicit number selection.");
        Assert.Contains(
            textToSpeechPlayer.Calls,
            call => call.Text.Contains("Nummer 1: Beispiel", StringComparison.Ordinal));
    }

    private static SpeechAssistantService CreateAssistant(
        ClientMessageBusSpeechInteractionSignals interactionSignals,
        QueuedSpeechInputClient speechInputClient,
        RecordingTextToSpeechPlayer textToSpeechPlayer,
        RecordingEarconPlayer earconPlayer,
        UserLanguageState userLanguageState,
        ConfirmationPolicy confirmationPolicy,
        string[]? wakeWordActivationForms = null)
    {
        var catalog = SpeechAssistantPostWakeTestCatalog.Create(new VoiceDialogSettings { ConfirmationPolicy = confirmationPolicy });
        var mdaCatalog = new FixedFormsCatalogDataClient(catalog);
        var applicationCatalogDialog = FormsCatalogDialogTestFactory.Create(
            interactionSignals,
            speechInputClient,
            textToSpeechPlayer,
            mdaCatalog,
            CatalogIntentParserFixtures.CreateParser(),
            userLanguageState);

        var assistantContext = SpeechAssistantContextTestFactory.Create(
            interactionSignals,
            SpeechAssistantContextTestFactory.CreateSetup(userLanguageState),
            new(speechInputClient),
            new(textToSpeechPlayer, earconPlayer),
            new FixedWakeWordProvider(wakeWordActivationForms ?? ["Okay"]),
            SpeechAssistantContextTestFactory.CreateDialogs(
                applicationCatalogDialog,
                new FixedFormSelectionDialog("main-form"),
                new EchoVoiceCommandDialog(speechInputClient, textToSpeechPlayer)),
            NullLogger<SpeechAssistantService>.Instance);

        return new SpeechAssistantService(assistantContext);
    }

    private static TimeoutException Describe(string message, RecordingTextToSpeechPlayer textToSpeechPlayer, Exception inner)
    {
        ArgumentNullException.ThrowIfNull(textToSpeechPlayer);
        ArgumentNullException.ThrowIfNull(inner);
        var spoken = string.Join(" | ", textToSpeechPlayer.Calls.Select(call => $"{call.LanguageCode}:{call.Text}"));
        return new TimeoutException($"{message} spoken=[{spoken}]", inner);
    }
}

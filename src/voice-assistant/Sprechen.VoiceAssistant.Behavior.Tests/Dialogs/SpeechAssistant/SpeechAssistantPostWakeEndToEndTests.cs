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

    [Fact]
    public async Task Workflow_WhenLeadingWakeActivationRepeats_AnnouncesWithoutPrematureReadyCue()
    {
        var fixture = new SpeechAssistantEndToEndFixture();
        var harness = new SpeechAssistantSelectionEndToEndHarness(fixture);
        var recorders = fixture.CreateFeedbackRecorders();
        var textToSpeechPlayer = recorders.TextToSpeechPlayer;
        var earconPlayer = recorders.EarconPlayer;

        await harness.EnqueueSessionEntryAndUtterancesAsync(
            4,
            ("Hey Alex. Okay Alex.", null), // Wiederholte Aktivierung ohne Befehl.
            ("Beispiel", 95), // Name der angekündigten Anwendung.
            ("hallo welt", null)); // Erste Testeingabe nach dem Start.

        await using var assistant = CreateAssistant(
            harness,
            textToSpeechPlayer,
            earconPlayer,
            wakeWordActivationForms: ["Okay Alex", "Hey Alex"]);

        await assistant.StartAsync(CancellationToken.None);

        await WaitForSpokenAsync(
            fixture,
            textToSpeechPlayer,
            "hallo welt",
            "Repeated bare wake activation did not reach the voice command after announcing.");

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
        var harness = new SpeechAssistantSelectionEndToEndHarness(fixture);
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();
        var earconPlayer = new RecordingEarconPlayer();

        await harness.EnqueueSessionEntryAndUtterancesAsync(
            3,
            ("Hey Alex. Okay Alex. Hilfe", null), // Wiederholte Aktivierung mit angehängtem Hilfebefehl.
            ("abbrechen", null));

        await using var assistant = CreateAssistant(
            harness,
            textToSpeechPlayer,
            earconPlayer,
            wakeWordActivationForms: ["Okay Alex", "Hey Alex"]);

        await assistant.StartAsync(CancellationToken.None);

        await WaitForSpokenAsync(
            fixture,
            textToSpeechPlayer,
            SpeechAssistantApplicationCatalogBuilder.HelpPrompt,
            "Repeated wake did not route only 'Hilfe' into the catalog.");

        Assert.Contains(
            textToSpeechPlayer.Calls,
            call => call.LanguageCode == "de" && call.Text == SpeechAssistantApplicationCatalogBuilder.HelpPrompt);
        Assert.DoesNotContain(textToSpeechPlayer.Calls, call => call.Text == GenericInvitation);
        Assert.DoesNotContain(
            textToSpeechPlayer.Calls,
            call => call.Text.Contains("Das habe ich nicht verstanden", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Workflow_WhenDeviceWakeOverrideEqualsApplicationName_RequiresSelectionAndKeepsRecoveryAvailable()
    {
        var fixture = new SpeechAssistantEndToEndFixture();
        var harness = new SpeechAssistantSelectionEndToEndHarness(fixture);
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();
        var earconPlayer = new RecordingEarconPlayer();

        await harness.EnqueueSessionEntryAndUtterancesAsync(
            5,
            ("Beispiel", null), // Abweichendes Aktivierungswort ohne Befehl.
            ("unbekannter katalogname", null),
            ("alle Anwendungen", null),
            ("eins", 95),
            ("hallo welt", null));

        await using var assistant = CreateAssistant(
            harness,
            textToSpeechPlayer,
            earconPlayer,
            wakeWordActivationForms: ["Beispiel"]);

        await assistant.StartAsync(CancellationToken.None);

        await WaitForSpokenAsync(
            fixture,
            textToSpeechPlayer,
            "hallo welt",
            "The colliding device wake override did not preserve list/number recovery.");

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
        SpeechAssistantSelectionEndToEndHarness harness,
        RecordingTextToSpeechPlayer textToSpeechPlayer,
        RecordingEarconPlayer earconPlayer,
        string[] wakeWordActivationForms)
    {
        var context = harness.CreateCatalogContext(
            SpeechAssistantPostWakeTestCatalog.CreatePostWakeCatalog(),
            textToSpeechPlayer,
            earconPlayer,
            wakeWordActivationForms);

        return new SpeechAssistantService(context);
    }

    private static async Task WaitForSpokenAsync(
        SpeechAssistantEndToEndFixture fixture,
        RecordingTextToSpeechPlayer textToSpeechPlayer,
        string text,
        string timeoutMessage)
    {
        try
        {
            await fixture.WaitUntilAsync(
                () => textToSpeechPlayer.Calls.Any(call => call.Text == text && call.LanguageCode == "de"),
                EndToEndTimeout);
        }
        catch (TimeoutException ex)
        {
            var spoken = string.Join(" | ", textToSpeechPlayer.Calls.Select(call => $"{call.LanguageCode}:{call.Text}"));
            throw new TimeoutException($"{timeoutMessage} spoken=[{spoken}]", ex);
        }
    }
}

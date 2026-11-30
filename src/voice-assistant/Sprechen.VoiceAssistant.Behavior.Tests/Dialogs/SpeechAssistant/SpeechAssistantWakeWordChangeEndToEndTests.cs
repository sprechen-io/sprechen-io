using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.VoiceAssistant.Behavior.Tests.TestDoubles;

namespace Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant;

[Collection(SpeechAssistantEndToEndTestCollection.Name)]
public sealed class SpeechAssistantWakeWordChangeEndToEndTests
{
    [Fact]
    public async Task Workflow_WhenWakeWordOverrideConfigured_RecognizesOverrideAndRunsVoiceCommand()
    {
        var fixture = new SpeechAssistantEndToEndFixture();
        var session = new SpeechAssistantWakeSessionSetup(fixture);
        var voiceSettings = session.VoiceSettings;
        var textToSpeechPlayer = session.TextToSpeechPlayer;
        var userLanguageState = session.UserLanguageState;
        await voiceSettings.SetWakeWordActivationFormsOverrideAsync(["Nova"], CancellationToken.None);

        await session.EnqueueSpeechAsync(
            2,
            ("Nova bitte Anwendungskatalog öffnen", null),
            ("hallo welt", null));

        await using var assistant = session.CreateAssistant(new FixedWakeWordProvider(["Nova"]));
        await session.StartAndWaitForLanguageAsync(assistant);

        try
        {
            await session.WaitForSpokenAsync("hallo welt");
        }
        catch (TimeoutException ex)
        {
            throw await session.CreateWakeOverrideTimeoutAsync(ex);
        }

        Assert.Equal("de", userLanguageState.SelectedIsoCode);
        Assert.Equal(PolitenessLevel.Formal, userLanguageState.SelectedPolitenessLevel);

        fixture.AssertNoPromptsWithPrefixes(
            textToSpeechPlayer,
            "ENTRY-COMMAND(",
            "HELP-USAGE(",
            "HELP-CATALOG(",
            "HELP-COMMANDS(",
            "HELP-LANGUAGE-CHANGE(",
            "ASK-POLITENESS(",
            "ASK-INTRO(",
            "WAKE-PROMPT(",
            "CHOOSE-LANGUAGE(",
            "CONFIRM(",
            "DONE(");

        var storedWakeWords = await voiceSettings.GetWakeWordActivationFormsOverrideAsync(CancellationToken.None);
        Assert.Equal(["Nova"], storedWakeWords);
    }
}

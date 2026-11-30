using Sprechen.VoiceAssistant.Behavior.Tests.TestDoubles;

namespace Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant;

[Collection(SpeechAssistantEndToEndTestCollection.Name)]
public sealed class SpeechAssistantInSessionLanguageChangeEndToEndTests
{
    [Fact]
    public async Task Workflow_WhenVoiceCommandChangesLanguage_RestartsActiveDialogInNewLanguage()
    {
        var scenario = new SpeechAssistantPreferenceChangeScenario(initialPoliteness: null);
        await scenario.EnqueueSpeechAsync(2, ("Okay bitte Anwendungskatalog oeffnen", null), ("hello world", null));

        var voiceCommandDialog = new SwitchLanguageThenEchoVoiceCommandDialog(
            scenario.SpeechInputClient,
            scenario.TextToSpeechPlayer,
            targetIsoCode: "en",
            SpeechAssistantPreferenceChangeScenario.PreservedValues);

        await using var assistant = scenario.CreateAssistant(voiceCommandDialog);
        await scenario.StartAndWaitForSpokenAsync(assistant, "hello world", "en");

        Assert.Equal("en", scenario.UserLanguageState.SelectedIsoCode);
        SpeechAssistantPreferenceChangeScenario.AssertDialogRestarted(voiceCommandDialog, restartedLanguage: "en");
    }
}

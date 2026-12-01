using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.VoiceAssistant.Behavior.Tests.TestDoubles;

namespace Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant;

[Collection(SpeechAssistantEndToEndTestCollection.Name)]
public sealed class SpeechAssistantInSessionPolitenessChangeEndToEndTests
{
    [Fact]
    public async Task Workflow_WhenVoiceCommandChangesPoliteness_RestartsActiveDialogInSameLanguageWithNewPoliteness()
    {
        var scenario = new SpeechAssistantPreferenceChangeScenario(PolitenessLevel.Formal);
        await scenario.EnqueueSpeechAsync(1, ("Okay bitte Anwendungskatalog oeffnen", null));

        var voiceCommandDialog = new SwitchPolitenessThenEchoVoiceCommandDialog(
            scenario.UserLanguageState,
            scenario.TextToSpeechPlayer,
            targetPolitenessLevel: PolitenessLevel.Informal,
            SpeechAssistantPreferenceChangeScenario.PreservedValues);

        await using var assistant = scenario.CreateAssistant(voiceCommandDialog);
        await scenario.StartAndWaitForSpokenAsync(assistant, "du", "de");

        Assert.Equal("de", scenario.UserLanguageState.SelectedIsoCode);
        Assert.Equal(PolitenessLevel.Informal, scenario.UserLanguageState.SelectedPolitenessLevel);
        SpeechAssistantPreferenceChangeScenario.AssertDialogRestarted(voiceCommandDialog, restartedLanguage: "de");
    }
}

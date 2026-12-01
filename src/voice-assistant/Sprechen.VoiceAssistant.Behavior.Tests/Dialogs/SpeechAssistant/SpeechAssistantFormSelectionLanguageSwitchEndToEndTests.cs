using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant;

[Collection(SpeechAssistantEndToEndTestCollection.Name)]
public sealed class SpeechAssistantFormSelectionLanguageSwitchEndToEndTests
{
    [Fact]
    public async Task Workflow_SessionConfiguredEnglish_UsesEnglishFormSelectionPrompts()
    {
        var fixture = new SpeechAssistantEndToEndFixture();
        var setup = new MultiFormSelectionTestSetup(fixture, "en", PolitenessLevel.Formal);
        await setup.EnqueueSessionEntryAndUtterancesAsync(
            4,
            ("Okay please open application catalog", null),
            ("one", 95),
            ("yes", 95),
            ("hello world", null));

        await using var assistant = setup.CreateAssistant(("form1", "Form One"), ("form2", "Form Two"));
        await assistant.StartAsync(CancellationToken.None);
        await setup.WaitForEchoAsync("hello world");

        var textToSpeechPlayer = setup.TextToSpeechPlayer;

        Assert.Equal("en", setup.UserLanguageState.SelectedIsoCode);
        Assert.Equal(PolitenessLevel.Formal, setup.UserLanguageState.SelectedPolitenessLevel);
        fixture.AssertNoPromptsWithPrefixes(
            textToSpeechPlayer,
            "ENTRY-COMMAND(",
            "CHOOSE-LANGUAGE(",
            "LANGUAGE-CHANGED(",
            "ASK-POLITENESS(",
            "ASK-INTRO(",
            "WAKE-PROMPT(",
            "CONFIRM(",
            "DONE(");
        Assert.Contains(textToSpeechPlayer.Calls, call => call.LanguageCode == "en" && call.Text.Contains("This application has", StringComparison.Ordinal));
        Assert.Contains(textToSpeechPlayer.Calls, call => call.LanguageCode == "en" && call.Text.Contains("Is that correct", StringComparison.Ordinal));
    }
}


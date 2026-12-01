using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant.SpeechAssistantCatalogAmbiguityTestCatalog;
using static Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant.SpeechAssistantCatalogAmbiguityTestInteraction;
using static Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant.SpeechAssistantSpokenPrompts;

namespace Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant;

[Collection(SpeechAssistantEndToEndTestCollection.Name)]
public sealed class SpeechAssistantCatalogAmbiguityWorkflowTests
{
    [Fact]
    public async Task Workflow_ThreeAmbiguousApplications_AnnouncesStableOrderAndLaunchesOnlyAfterUniqueNumber()
    {
        var fixture = new SpeechAssistantEndToEndFixture();
        var catalog = CreateTravelCatalog(ConfirmationPolicy.Always);
        var interaction = new SpeechAssistantCatalogAmbiguityTestInteraction(fixture, catalog);
        await using var assistant = await interaction.StartWorkflowAsync(
            5,
            ("Okay", null),
            ("Reise", 95),
            ("zwei", 95),
            ("ja", 95),
            ("Nachfolger erreicht", null));

        var textToSpeechPlayer = interaction.TextToSpeechPlayer;
        await fixture.WaitForSpokenAsync(textToSpeechPlayer, "Nachfolger erreicht", EndToEndTimeout);

        var spoken = Snapshot(textToSpeechPlayer);
        var ambiguityIndex = FindIndex(spoken, "Ich habe 3 passende Anwendungen gefunden.");
        var thirdIndex = AssertNumberedOptions(
            spoken,
            ambiguityIndex,
            "Nummer 1: Reise Alpha.",
            "Nummer 2: Reise Beta.",
            "Nummer 3: Reise Gamma.");
        var selectPromptIndex = FindIndex(spoken, ListSelectPrompt, thirdIndex + 1);
        var confirmationIndex = FindIndex(spoken, "Reise Beta. Ist das richtig?", selectPromptIndex + 1);
        var launchIndex = FindIndex(spoken, "Starte Reise Beta.", confirmationIndex + 1);

        Assert.True(selectPromptIndex > thirdIndex, DescribeCalls(spoken));
        Assert.True(confirmationIndex > selectPromptIndex, DescribeCalls(spoken));
        Assert.True(launchIndex > confirmationIndex, DescribeCalls(spoken));

        var ambiguityWindow = spoken[(ambiguityIndex + 1)..confirmationIndex];
        Assert.Equal(1, ambiguityWindow.Count(text => text == "Nummer 1: Reise Alpha."));
        Assert.Equal(1, ambiguityWindow.Count(text => text == "Nummer 2: Reise Beta."));
        Assert.Equal(1, ambiguityWindow.Count(text => text == "Nummer 3: Reise Gamma."));
        Assert.DoesNotContain(ambiguityWindow, text => text.Contains("Ist das richtig", StringComparison.Ordinal));
        Assert.DoesNotContain(ambiguityWindow, text => text.StartsWith("Starte ", StringComparison.Ordinal));
    }
}

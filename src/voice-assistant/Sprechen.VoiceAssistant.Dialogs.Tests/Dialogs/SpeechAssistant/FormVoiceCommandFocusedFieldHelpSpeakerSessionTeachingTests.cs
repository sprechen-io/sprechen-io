using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFocusedFieldHelpSpeakerTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandFocusedFieldHelpSpeakerTests))]
public sealed class FormVoiceCommandFocusedFieldHelpSpeakerSessionTeachingTests
{
    [Fact]
    public async Task SpeakAsync_SecondHelpOnSameField_RepeatsFieldContentWithoutBoilerplate()
    {
        var help = new FormVoiceCommandFocusedFieldHelpSpeakerTestFixture();
        var stateTracker = new TestFormVoiceCommandDialogStateTracker();
        var runtime = CreateRuntime(() => CreateField(), index: 3, total: 7);

        await help.SpeakAsync(runtime, stateTracker);
        await help.SpeakAsync(runtime, stateTracker);

        // Beim zweiten Hilfeaufruf für dasselbe Feld bleiben die Feldinformationen erhalten; die beiden Befehlshinweise entfallen.
        Assert.Equal(10, help.Calls.Count);
        var secondHelp = help.Calls.Skip(6).Select(call => call.Text).ToArray();
        Assert.Equal("Feld 3 von 7 heißt Feld.", secondHelp[0]);
        Assert.Equal("Hilfetext", secondHelp[1]);
        Assert.Equal("Beispielwert", secondHelp[2]);
        Assert.Contains("1: Alpha", secondHelp[3], StringComparison.Ordinal);
        Assert.All(secondHelp, text => Assert.DoesNotContain("welche Befehle", text, StringComparison.Ordinal));
        Assert.All(secondHelp, text => Assert.DoesNotContain("Okay Alex", text, StringComparison.Ordinal));
    }

    [Fact]
    public async Task SpeakAsync_FirstHelpOnAnotherField_TeachesBoilerplateAgain()
    {
        var help = new FormVoiceCommandFocusedFieldHelpSpeakerTestFixture();
        var stateTracker = new TestFormVoiceCommandDialogStateTracker();
        var firstRuntime = CreateRuntime(() => CreateFieldWithoutHelp(fieldId: "firstField"), index: 1, total: 2);
        var secondRuntime = CreateRuntime(() => CreateFieldWithoutHelp(fieldId: "secondField"), index: 2, total: 2);

        await help.SpeakAsync(firstRuntime, stateTracker);
        await help.SpeakAsync(secondRuntime, stateTracker);

        // Der Zustandstracker merkt sich die Befehlshinweise je Feld; beim zweiten Feld werden sie erneut angefordert.
        Assert.Equal(6, help.Calls.Count);
        Assert.Contains("welche Befehle", help.Calls[1].Text, StringComparison.Ordinal);
        Assert.Contains("Okay Alex Hilfe", help.Calls[2].Text, StringComparison.Ordinal);
        Assert.Contains("welche Befehle", help.Calls[4].Text, StringComparison.Ordinal);
        Assert.Contains("Okay Alex Hilfe", help.Calls[5].Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SpeakAsync_WithFreshSessionTracker_TeachesBoilerplateAgain()
    {
        var help = new FormVoiceCommandFocusedFieldHelpSpeakerTestFixture();
        var runtime = CreateRuntime(() => CreateFieldWithoutHelp(), index: 1, total: 2);

        await help.SpeakAsync(runtime);
        await help.SpeakAsync(runtime);

        // Ein neuer Zustandstracker erlaubt die Befehlshinweise auch für dasselbe Feld erneut.
        Assert.Equal(6, help.Calls.Count);
        Assert.Contains("welche Befehle", help.Calls[4].Text, StringComparison.Ordinal);
        Assert.Contains("Okay Alex Hilfe", help.Calls[5].Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SpeakAsync_LatchesFieldScopedTopicKeys_ExactlyOnceAcrossTwoHelps()
    {
        var help = new FormVoiceCommandFocusedFieldHelpSpeakerTestFixture();
        var stateTracker = new TestFormVoiceCommandDialogStateTracker();
        var runtime = CreateRuntime(() => CreateField(), index: 3, total: 7);

        await help.SpeakAsync(runtime, stateTracker);
        await help.SpeakAsync(runtime, stateTracker);

        // Die beiden Themenschlüssel enthalten die Feldkennung und werden jeweils einmal im Zustandstracker hinterlegt.
        Assert.Single(stateTracker.TaughtTeachingTopics, $"{DialogTeachOnceTopics.HelpCommandsPointer}:field");
        Assert.Single(stateTracker.TaughtTeachingTopics, $"{DialogTeachOnceTopics.HelpCommandAnchor}:field");
        Assert.Equal(2, stateTracker.TaughtTeachingTopics.Count);
    }

    [Fact]
    public async Task SpeakAsync_WhenFocusedFieldIdIsWhitespace_Throws()
    {
        var help = new FormVoiceCommandFocusedFieldHelpSpeakerTestFixture();
        var runtime = CreateRuntime(() => CreateField(fieldId: " "), index: 3, total: 7);

        // Ohne gültige Feldkennung lassen sich die einmaligen Hinweise keinem Feld zuordnen; der Aufruf bricht daher vor der Ansage ab.
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => help.SpeakAsync(runtime));
        Assert.Empty(help.Calls);
    }
}

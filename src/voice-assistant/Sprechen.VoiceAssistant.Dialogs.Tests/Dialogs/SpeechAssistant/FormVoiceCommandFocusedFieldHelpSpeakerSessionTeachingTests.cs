using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFocusedFieldHelpSpeakerTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandFocusedFieldHelpSpeakerTests))]
public sealed class FormVoiceCommandFocusedFieldHelpSpeakerSessionTeachingTests
{
    [Fact]
    public async Task SpeakAsync_SecondHelpOnSameField_RepeatsFieldContentWithoutBoilerplate()
    {
        var speechService = new RecordingSpeechService();
        var speaker = new FormVoiceCommandFocusedFieldHelpSpeaker(speechService);
        var stateTracker = new TestFormVoiceCommandDialogStateTracker();
        var runtime = CreateRuntime(() => CreateField(), index: 3, total: 7);

        await speaker.SpeakAsync(runtime.Object, stateTracker, "de", new VoiceDialogSettings(), CancellationToken.None);
        await speaker.SpeakAsync(runtime.Object, stateTracker, "de", new VoiceDialogSettings(), CancellationToken.None);

        // Beim zweiten Hilfeaufruf für dasselbe Feld bleiben die Feldinformationen erhalten; die beiden Befehlshinweise entfallen.
        Assert.Equal(10, speechService.Calls.Count);
        var secondHelp = speechService.Calls.Skip(6).Select(call => call.Text).ToArray();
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
        var speechService = new RecordingSpeechService();
        var speaker = new FormVoiceCommandFocusedFieldHelpSpeaker(speechService);
        var stateTracker = new TestFormVoiceCommandDialogStateTracker();
        var firstRuntime = CreateRuntime(() => CreateFieldWithoutHelp(fieldId: "firstField"), index: 1, total: 2);
        var secondRuntime = CreateRuntime(() => CreateFieldWithoutHelp(fieldId: "secondField"), index: 2, total: 2);

        await speaker.SpeakAsync(firstRuntime.Object, stateTracker, "de", new VoiceDialogSettings(), CancellationToken.None);
        await speaker.SpeakAsync(secondRuntime.Object, stateTracker, "de", new VoiceDialogSettings(), CancellationToken.None);

        // Der Zustandstracker merkt sich die Befehlshinweise je Feld; beim zweiten Feld werden sie erneut angefordert.
        Assert.Equal(6, speechService.Calls.Count);
        Assert.Contains("welche Befehle", speechService.Calls[1].Text, StringComparison.Ordinal);
        Assert.Contains("Okay Alex Hilfe", speechService.Calls[2].Text, StringComparison.Ordinal);
        Assert.Contains("welche Befehle", speechService.Calls[4].Text, StringComparison.Ordinal);
        Assert.Contains("Okay Alex Hilfe", speechService.Calls[5].Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SpeakAsync_WithFreshSessionTracker_TeachesBoilerplateAgain()
    {
        var speechService = new RecordingSpeechService();
        var speaker = new FormVoiceCommandFocusedFieldHelpSpeaker(speechService);
        var runtime = CreateRuntime(() => CreateFieldWithoutHelp(), index: 1, total: 2);

        await speaker.SpeakAsync(runtime.Object, new TestFormVoiceCommandDialogStateTracker(), "de", new VoiceDialogSettings(), CancellationToken.None);
        await speaker.SpeakAsync(runtime.Object, new TestFormVoiceCommandDialogStateTracker(), "de", new VoiceDialogSettings(), CancellationToken.None);

        // Ein neuer Zustandstracker erlaubt die Befehlshinweise auch für dasselbe Feld erneut.
        Assert.Equal(6, speechService.Calls.Count);
        Assert.Contains("welche Befehle", speechService.Calls[4].Text, StringComparison.Ordinal);
        Assert.Contains("Okay Alex Hilfe", speechService.Calls[5].Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SpeakAsync_LatchesFieldScopedTopicKeys_ExactlyOnceAcrossTwoHelps()
    {
        var speechService = new RecordingSpeechService();
        var speaker = new FormVoiceCommandFocusedFieldHelpSpeaker(speechService);
        var stateTracker = new TestFormVoiceCommandDialogStateTracker();
        var runtime = CreateRuntime(() => CreateField(), index: 3, total: 7);

        await speaker.SpeakAsync(runtime.Object, stateTracker, "de", new VoiceDialogSettings(), CancellationToken.None);
        await speaker.SpeakAsync(runtime.Object, stateTracker, "de", new VoiceDialogSettings(), CancellationToken.None);

        // Die beiden Themenschlüssel enthalten die Feldkennung und werden jeweils einmal im Zustandstracker hinterlegt.
        Assert.Single(stateTracker.TaughtTeachingTopics, $"{DialogTeachOnceTopics.HelpCommandsPointer}:field");
        Assert.Single(stateTracker.TaughtTeachingTopics, $"{DialogTeachOnceTopics.HelpCommandAnchor}:field");
        Assert.Equal(2, stateTracker.TaughtTeachingTopics.Count);
    }

    [Fact]
    public async Task SpeakAsync_WhenFocusedFieldIdIsWhitespace_Throws()
    {
        var speechService = new RecordingSpeechService();
        var speaker = new FormVoiceCommandFocusedFieldHelpSpeaker(speechService);
        var runtime = CreateRuntime(() => CreateField(fieldId: " "), index: 3, total: 7);

        // Ohne gültige Feldkennung lassen sich die einmaligen Hinweise keinem Feld zuordnen; der Aufruf bricht daher vor der Ansage ab.
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => speaker.SpeakAsync(runtime.Object, new TestFormVoiceCommandDialogStateTracker(), "de", new VoiceDialogSettings(), CancellationToken.None));
        Assert.Empty(speechService.Calls);
    }
}

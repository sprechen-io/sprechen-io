using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFocusedFieldHelpSpeakerTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandFocusedFieldHelpSpeakerTests))]
public sealed class FormVoiceCommandFocusedFieldHelpSpeakerTests
{
    [Fact]
    public async Task SpeakAsync_WhenFocusedFieldHasHelpExamplesAndOptions_SpeaksFieldSegmentsThenCommandsPointer()
    {
        var help = new FormVoiceCommandFocusedFieldHelpSpeakerTestFixture();
        var runtime = CreateRuntime(() => CreateField(), index: 3, total: 7);

        await help.SpeakAsync(runtime);

        // Nach den Feldinformationen folgt ein Verweis auf die Befehlsliste; deren vollständiger Inhalt wird hier nicht eingefügt.
        Assert.Equal(6, help.Calls.Count);
        Assert.Equal("Feld 3 von 7 heißt Feld.", help.Calls[0].Text);
        Assert.Equal("Hilfetext", help.Calls[1].Text);
        Assert.Equal("Beispielwert", help.Calls[2].Text);
        Assert.Contains("1: Alpha", help.Calls[3].Text, StringComparison.Ordinal);
        Assert.Contains("2: Beta", help.Calls[3].Text, StringComparison.Ordinal);
        Assert.Contains("welche Befehle", help.Calls[4].Text, StringComparison.Ordinal);
        // Der letzte Text nennt ein Beispiel mit Aktivierungswort.
        Assert.Contains("Okay Alex Hilfe", help.Calls[5].Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SpeakAsync_WhenFieldHasNoHelpExamplesOrOptions_SpeaksCommandsPointerThenAnchorHint()
    {
        var help = new FormVoiceCommandFocusedFieldHelpSpeakerTestFixture();
        var runtime = CreateRuntime(() => CreateFieldWithoutHelp(), index: 1, total: 2);

        await help.SpeakAsync(runtime);

        Assert.Equal(3, help.Calls.Count);
        Assert.Equal("Feld 1 von 2 heißt Feld.", help.Calls[0].Text);
        Assert.Contains("Befehle", help.Calls[1].Text, StringComparison.Ordinal);
        Assert.Contains("Okay Alex Hilfe", help.Calls[2].Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SpeakAsync_OpensWithPositionAndLabel_BeforeExpectationExamplesAndOptions()
    {
        var help = new FormVoiceCommandFocusedFieldHelpSpeakerTestFixture();
        var runtime = CreateRuntime(() => CreateField(), index: 3, total: 7);

        await help.SpeakAsync(runtime);

        Assert.Equal(6, help.Calls.Count);
        Assert.Equal("Feld 3 von 7 heißt Feld.", help.Calls[0].Text);
        Assert.Equal("Hilfetext", help.Calls[1].Text);
        Assert.Equal("Beispielwert", help.Calls[2].Text);
        Assert.Contains("1: Alpha", help.Calls[3].Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SpeakAsync_WhenFieldHasNoHelpText_StillOpensWithPositionAndLabel()
    {
        var help = new FormVoiceCommandFocusedFieldHelpSpeakerTestFixture();
        var runtime = CreateRuntime(() => CreateFieldWithoutHelp(), index: 1, total: 2);

        await help.SpeakAsync(runtime);

        Assert.Equal(3, help.Calls.Count);
        Assert.Equal("Feld 1 von 2 heißt Feld.", help.Calls[0].Text);
        Assert.Contains("Befehle", help.Calls[1].Text, StringComparison.Ordinal);
        Assert.Contains("Okay Alex Hilfe", help.Calls[2].Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SpeakAsync_WhenHelpTextIsWhitespaceOnly_SkipsTheHelpTextSegmentButStillOpens()
    {
        var help = new FormVoiceCommandFocusedFieldHelpSpeakerTestFixture();
        var runtime = CreateRuntime(() => CreateFieldWithWhitespaceHelp(), index: 1, total: 2);

        await help.SpeakAsync(runtime);

        Assert.Equal(3, help.Calls.Count);
        Assert.Equal("Feld 1 von 2 heißt Feld.", help.Calls[0].Text);
        Assert.Contains("welche Befehle", help.Calls[1].Text, StringComparison.Ordinal);
        Assert.Contains("Okay Alex Hilfe", help.Calls[2].Text, StringComparison.Ordinal);
        Assert.All(help.Calls, call => Assert.False(string.IsNullOrWhiteSpace(call.Text)));
    }

    [Fact]
    public async Task SpeakAsync_WhenFieldHasNoHelpTextButOptions_SpeaksOpeningThenOptionsWithoutExpectationSegment()
    {
        var help = new FormVoiceCommandFocusedFieldHelpSpeakerTestFixture();
        var runtime = CreateRuntime(() => CreateFieldWithOptionsButNoHelp(), index: 2, total: 5);

        await help.SpeakAsync(runtime);

        Assert.Equal(4, help.Calls.Count);
        Assert.Equal("Feld 2 von 5 heißt Feld.", help.Calls[0].Text);
        Assert.Contains("1: Alpha", help.Calls[1].Text, StringComparison.Ordinal);
        Assert.Contains("2: Beta", help.Calls[1].Text, StringComparison.Ordinal);
        Assert.Contains("welche Befehle", help.Calls[2].Text, StringComparison.Ordinal);
        Assert.Contains("Okay Alex Hilfe", help.Calls[3].Text, StringComparison.Ordinal);
    }
}

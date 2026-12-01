using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFocusedFieldHelpSpeakerTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandFocusedFieldHelpSpeakerTests))]
public sealed class FormVoiceCommandFocusedFieldHelpSpeakerTests
{
    [Fact]
    public async Task SpeakAsync_WhenFocusedFieldHasHelpExamplesAndOptions_SpeaksFieldSegmentsThenCommandsPointer()
    {
        var calls = await SpeakFieldWithHelpExamplesAndOptionsAsync();

        // Nach den Feldinformationen folgt ein Verweis auf die Befehlsliste; deren vollständiger Inhalt wird hier nicht eingefügt.
        Assert.Equal(6, calls.Count);
        Assert.Equal("Feld 3 von 7 heißt Feld.", calls[0].Text);
        Assert.Equal("Hilfetext", calls[1].Text);
        Assert.Equal("Beispielwert", calls[2].Text);
        Assert.Contains("1: Alpha", calls[3].Text, StringComparison.Ordinal);
        Assert.Contains("2: Beta", calls[3].Text, StringComparison.Ordinal);
        Assert.Contains("welche Befehle", calls[4].Text, StringComparison.Ordinal);
        // Der letzte Text nennt ein Beispiel mit Aktivierungswort.
        Assert.Contains("Okay Alex Hilfe", calls[5].Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SpeakAsync_WhenFieldHasNoHelpExamplesOrOptions_SpeaksCommandsPointerThenAnchorHint()
    {
        var calls = await SpeakFieldWithoutHelpExamplesOrOptionsAsync();

        Assert.Equal(3, calls.Count);
        Assert.Equal("Feld 1 von 2 heißt Feld.", calls[0].Text);
        Assert.Contains("Befehle", calls[1].Text, StringComparison.Ordinal);
        Assert.Contains("Okay Alex Hilfe", calls[2].Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SpeakAsync_OpensWithPositionAndLabel_BeforeExpectationExamplesAndOptions()
    {
        var calls = await SpeakFieldWithHelpExamplesAndOptionsAsync();

        Assert.Equal(6, calls.Count);
        Assert.Equal("Feld 3 von 7 heißt Feld.", calls[0].Text);
        Assert.Equal("Hilfetext", calls[1].Text);
        Assert.Equal("Beispielwert", calls[2].Text);
        Assert.Contains("1: Alpha", calls[3].Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SpeakAsync_WhenFieldHasNoHelpText_StillOpensWithPositionAndLabel()
    {
        var calls = await SpeakFieldWithoutHelpExamplesOrOptionsAsync();

        Assert.Equal(3, calls.Count);
        Assert.Equal("Feld 1 von 2 heißt Feld.", calls[0].Text);
        Assert.Contains("Befehle", calls[1].Text, StringComparison.Ordinal);
        Assert.Contains("Okay Alex Hilfe", calls[2].Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SpeakAsync_WhenHelpTextIsWhitespaceOnly_SkipsTheHelpTextSegmentButStillOpens()
    {
        var calls = await SpeakFieldHelpAsync(CreateFieldWithWhitespaceHelp(), index: 1, total: 2);

        Assert.Equal(3, calls.Count);
        Assert.Equal("Feld 1 von 2 heißt Feld.", calls[0].Text);
        Assert.Contains("welche Befehle", calls[1].Text, StringComparison.Ordinal);
        Assert.Contains("Okay Alex Hilfe", calls[2].Text, StringComparison.Ordinal);
        Assert.All(calls, call => Assert.False(string.IsNullOrWhiteSpace(call.Text)));
    }

    [Fact]
    public async Task SpeakAsync_WhenFieldHasNoHelpTextButOptions_SpeaksOpeningThenOptionsWithoutExpectationSegment()
    {
        var calls = await SpeakFieldHelpAsync(CreateFieldWithOptionsButNoHelp(), index: 2, total: 5);

        Assert.Equal(4, calls.Count);
        Assert.Equal("Feld 2 von 5 heißt Feld.", calls[0].Text);
        Assert.Contains("1: Alpha", calls[1].Text, StringComparison.Ordinal);
        Assert.Contains("2: Beta", calls[1].Text, StringComparison.Ordinal);
        Assert.Contains("welche Befehle", calls[2].Text, StringComparison.Ordinal);
        Assert.Contains("Okay Alex Hilfe", calls[3].Text, StringComparison.Ordinal);
    }

    private static Task<IReadOnlyList<(string Text, string IsoCode, double SpeechRate)>> SpeakFieldWithHelpExamplesAndOptionsAsync()
        => SpeakFieldHelpAsync(CreateField(), index: 3, total: 7);

    private static Task<IReadOnlyList<(string Text, string IsoCode, double SpeechRate)>> SpeakFieldWithoutHelpExamplesOrOptionsAsync()
        => SpeakFieldHelpAsync(CreateFieldWithoutHelp(), index: 1, total: 2);
}

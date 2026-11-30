using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFocusedFieldHelpSpeakerTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandFocusedFieldHelpSpeakerTests))]
public sealed class FormVoiceCommandFocusedFieldHelpSpeakerTests
{
    [Fact]
    public async Task SpeakAsync_WhenFocusedFieldHasHelpExamplesAndOptions_SpeaksFieldSegmentsThenCommandsPointer()
    {
        var speechService = new RecordingSpeechService();
        var speaker = new FormVoiceCommandFocusedFieldHelpSpeaker(speechService);
        var runtime = CreateRuntime(() => CreateField(), index: 3, total: 7);

        await speaker.SpeakAsync(runtime.Object, new TestFormVoiceCommandDialogStateTracker(), "de", new VoiceDialogSettings(), CancellationToken.None);

        // Nach den Feldinformationen folgt ein Verweis auf die Befehlsliste; deren vollständiger Inhalt wird hier nicht eingefügt.
        Assert.Equal(6, speechService.Calls.Count);
        Assert.Equal("Feld 3 von 7 heißt Feld.", speechService.Calls[0].Text);
        Assert.Equal("Hilfetext", speechService.Calls[1].Text);
        Assert.Equal("Beispielwert", speechService.Calls[2].Text);
        Assert.Contains("1: Alpha", speechService.Calls[3].Text, StringComparison.Ordinal);
        Assert.Contains("2: Beta", speechService.Calls[3].Text, StringComparison.Ordinal);
        Assert.Contains("welche Befehle", speechService.Calls[4].Text, StringComparison.Ordinal);
        // Der letzte Text nennt ein Beispiel mit Aktivierungswort.
        Assert.Contains("Okay Alex Hilfe", speechService.Calls[5].Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SpeakAsync_WhenFieldHasNoHelpExamplesOrOptions_SpeaksCommandsPointerThenAnchorHint()
    {
        var speechService = new RecordingSpeechService();
        var speaker = new FormVoiceCommandFocusedFieldHelpSpeaker(speechService);
        var runtime = CreateRuntime(() => CreateFieldWithoutHelp(), index: 1, total: 2);

        await speaker.SpeakAsync(runtime.Object, new TestFormVoiceCommandDialogStateTracker(), "de", new VoiceDialogSettings(), CancellationToken.None);

        Assert.Equal(3, speechService.Calls.Count);
        Assert.Equal("Feld 1 von 2 heißt Feld.", speechService.Calls[0].Text);
        Assert.Contains("Befehle", speechService.Calls[1].Text, StringComparison.Ordinal);
        Assert.Contains("Okay Alex Hilfe", speechService.Calls[2].Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SpeakAsync_OpensWithPositionAndLabel_BeforeExpectationExamplesAndOptions()
    {
        var speechService = new RecordingSpeechService();
        var speaker = new FormVoiceCommandFocusedFieldHelpSpeaker(speechService);
        var runtime = CreateRuntime(() => CreateField(), index: 3, total: 7);

        await speaker.SpeakAsync(runtime.Object, new TestFormVoiceCommandDialogStateTracker(), "de", new VoiceDialogSettings(), CancellationToken.None);

        Assert.Equal(6, speechService.Calls.Count);
        Assert.Equal("Feld 3 von 7 heißt Feld.", speechService.Calls[0].Text);
        Assert.Equal("Hilfetext", speechService.Calls[1].Text);
        Assert.Equal("Beispielwert", speechService.Calls[2].Text);
        Assert.Contains("1: Alpha", speechService.Calls[3].Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SpeakAsync_WhenFieldHasNoHelpText_StillOpensWithPositionAndLabel()
    {
        var speechService = new RecordingSpeechService();
        var speaker = new FormVoiceCommandFocusedFieldHelpSpeaker(speechService);
        var runtime = CreateRuntime(() => CreateFieldWithoutHelp(), index: 1, total: 2);

        await speaker.SpeakAsync(runtime.Object, new TestFormVoiceCommandDialogStateTracker(), "de", new VoiceDialogSettings(), CancellationToken.None);

        Assert.Equal(3, speechService.Calls.Count);
        Assert.Equal("Feld 1 von 2 heißt Feld.", speechService.Calls[0].Text);
        Assert.Contains("Befehle", speechService.Calls[1].Text, StringComparison.Ordinal);
        Assert.Contains("Okay Alex Hilfe", speechService.Calls[2].Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SpeakAsync_WhenHelpTextIsWhitespaceOnly_SkipsTheHelpTextSegmentButStillOpens()
    {
        var speechService = new RecordingSpeechService();
        var speaker = new FormVoiceCommandFocusedFieldHelpSpeaker(speechService);
        var runtime = CreateRuntime(() => CreateFieldWithWhitespaceHelp(), index: 1, total: 2);

        await speaker.SpeakAsync(runtime.Object, new TestFormVoiceCommandDialogStateTracker(), "de", new VoiceDialogSettings(), CancellationToken.None);

        Assert.Equal(3, speechService.Calls.Count);
        Assert.Equal("Feld 1 von 2 heißt Feld.", speechService.Calls[0].Text);
        Assert.Contains("welche Befehle", speechService.Calls[1].Text, StringComparison.Ordinal);
        Assert.Contains("Okay Alex Hilfe", speechService.Calls[2].Text, StringComparison.Ordinal);
        Assert.All(speechService.Calls, call => Assert.False(string.IsNullOrWhiteSpace(call.Text)));
    }

    [Fact]
    public async Task SpeakAsync_WhenFieldHasNoHelpTextButOptions_SpeaksOpeningThenOptionsWithoutExpectationSegment()
    {
        var speechService = new RecordingSpeechService();
        var speaker = new FormVoiceCommandFocusedFieldHelpSpeaker(speechService);
        var runtime = CreateRuntime(() => CreateFieldWithOptionsButNoHelp(), index: 2, total: 5);

        await speaker.SpeakAsync(runtime.Object, new TestFormVoiceCommandDialogStateTracker(), "de", new VoiceDialogSettings(), CancellationToken.None);

        Assert.Equal(4, speechService.Calls.Count);
        Assert.Equal("Feld 2 von 5 heißt Feld.", speechService.Calls[0].Text);
        Assert.Contains("1: Alpha", speechService.Calls[1].Text, StringComparison.Ordinal);
        Assert.Contains("2: Beta", speechService.Calls[1].Text, StringComparison.Ordinal);
        Assert.Contains("welche Befehle", speechService.Calls[2].Text, StringComparison.Ordinal);
        Assert.Contains("Okay Alex Hilfe", speechService.Calls[3].Text, StringComparison.Ordinal);
    }
}

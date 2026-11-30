using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandTranscriptInterpretationTestScenario;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandTranscriptInterpretationServiceTests))]
public sealed class FormVoiceCommandTranscriptInterpretationChoiceFieldTests
{
    [Fact]
    public void Interpret_WhenNonTextOptionLabelSpokenVerbatim_DoesNotExecuteCommand()
    {
        var service = new FormVoiceCommandTranscriptInterpretationService();
        var contract = CreateMinimalContract();
        var context = CreateContext(contract);
        var field = CreateCareChoiceFieldSnapshot();

        var interpretation = service.Interpret(
            context,
            field,
            expectedInputMode: InputMode.Voice,
            transcript: "hilfe zur pflege");

        Assert.True(interpretation.HasParsedCommand);
        Assert.Equal(GlobalCommandIds.Help, interpretation.ParsedCommandId);
        Assert.False(interpretation.ShouldExecuteParsedCommand);
    }

    [Fact]
    public void Interpret_WhenNonTextOptionCodeSpokenVerbatim_DoesNotExecuteCommand()
    {
        var service = new FormVoiceCommandTranscriptInterpretationService();
        var contract = CreateMinimalContract();
        var context = CreateContext(contract);
        var field = CreateSingleSelectFieldSnapshot(
        [
            new FormChoiceOption("weiter", "Etwas Anderes"),
            new FormChoiceOption("haushalt", "Hilfe im Haushalt")
        ]);

        var interpretation = service.Interpret(
            context,
            field,
            expectedInputMode: InputMode.Voice,
            transcript: "weiter");

        Assert.True(interpretation.HasParsedCommand);
        Assert.Equal(GlobalCommandIds.Next, interpretation.ParsedCommandId);
        Assert.False(interpretation.ShouldExecuteParsedCommand);
    }

    [Fact]
    public void Interpret_WhenNonTextIsolatedCommandWord_StaysContent()
    {
        var service = new FormVoiceCommandTranscriptInterpretationService();
        var contract = CreateMinimalContract();
        var context = CreateContext(contract);
        var field = CreateCareChoiceFieldSnapshot();

        var interpretation = service.Interpret(
            context,
            field,
            expectedInputMode: InputMode.Voice,
            transcript: "hilfe");

        // Im Auswahlfeld bleibt „hilfe“ ohne Aktivierungsform Eingabe; eine Optionsauswahl wird hier noch nicht durchgeführt.
        Assert.True(interpretation.HasParsedCommand);
        Assert.Equal(GlobalCommandIds.Help, interpretation.ParsedCommandId);
        Assert.False(interpretation.ShouldExecuteParsedCommand);
    }

    [Fact]
    public void Interpret_WhenNonTextOkayAnchoredCommandWord_ExecutesCommand()
    {
        var service = new FormVoiceCommandTranscriptInterpretationService();
        var contract = CreateMinimalContract();
        var context = CreateContext(contract);
        var field = CreateCareChoiceFieldSnapshot();

        var interpretation = service.Interpret(
            context,
            field,
            expectedInputMode: InputMode.Voice,
            transcript: "okay hilfe");

        Assert.True(interpretation.HasParsedCommand);
        Assert.Equal(GlobalCommandIds.Help, interpretation.ParsedCommandId);
        Assert.True(interpretation.ShouldExecuteParsedCommand);
    }

    [Fact]
    public void Interpret_WhenNonTextExplicitCommandPrefixCollidesWithOption_ExecutesCommand()
    {
        var service = new FormVoiceCommandTranscriptInterpretationService();
        var contract = CreateMinimalContract();
        var context = CreateContext(contract);
        var field = CreateCareChoiceFieldSnapshot();

        var interpretation = service.Interpret(
            context,
            field,
            expectedInputMode: InputMode.Voice,
            transcript: "befehl hilfe");

        Assert.True(interpretation.HasExplicitCommandPrefix);
        Assert.True(interpretation.HasParsedCommand);
        Assert.Equal(GlobalCommandIds.Help, interpretation.ParsedCommandId);
        Assert.True(interpretation.ShouldExecuteParsedCommand);
    }

    [Fact]
    public void Interpret_WhenNonTextSafetyCommandWordCollidesWithOptionLabel_StaysContentSelection()
    {
        var service = new FormVoiceCommandTranscriptInterpretationService();
        var contract = CreateMinimalContract();
        var context = CreateContext(contract);
        var field = CreateSingleSelectFieldSnapshot(
        [
            new FormChoiceOption("abbrechen", "Abbrechen"),
            new FormChoiceOption("weiter", "Weiter")
        ]);

        var interpretation = service.Interpret(
            context,
            field,
            expectedInputMode: InputMode.Voice,
            transcript: "abbrechen");

        // Die Option „Abbrechen“ darf ohne Aktivierungsform keinen Abbruchbefehl auslösen.
        Assert.True(interpretation.HasParsedCommand);
        Assert.Equal(GlobalCommandIds.Cancel, interpretation.ParsedCommandId);
        Assert.False(interpretation.ShouldExecuteParsedCommand);
    }
}

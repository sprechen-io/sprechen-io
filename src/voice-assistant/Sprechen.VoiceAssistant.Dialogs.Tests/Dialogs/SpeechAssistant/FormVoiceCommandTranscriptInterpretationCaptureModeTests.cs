using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandTranscriptInterpretationTestScenario;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandTranscriptInterpretationServiceTests))]
public sealed class FormVoiceCommandTranscriptInterpretationCaptureModeTests
{
    [Theory]
    [InlineData("wiederholen", GlobalCommandIds.Repeat)]
    [InlineData("abbrechen", GlobalCommandIds.Cancel)]
    public void Interpret_WhenDigitsModeAndBareCommandWord_StaysContent(string transcript, string expectedCommandId)
    {
        var service = new FormVoiceCommandTranscriptInterpretationService();
        var contract = CreateMinimalContract();
        var context = CreateContext(contract);
        var field = CreateFieldSnapshot(inputMode: InputMode.Digits, codeStyle: false);

        var interpretation = service.Interpret(
            context,
            field,
            expectedInputMode: InputMode.Digits,
            transcript: transcript);

        // Die beiden Befehlswörter bleiben im Ziffernmodus ohne Aktivierungsform für die weitere Eingabeinterpretation erhalten.
        Assert.True(interpretation.IsDigitsMode);
        Assert.True(interpretation.HasParsedCommand);
        Assert.Equal(expectedCommandId, interpretation.ParsedCommandId);
        Assert.False(interpretation.ShouldExecuteParsedCommandInDigitsMode);
    }

    [Theory]
    [InlineData("okay wiederholen", GlobalCommandIds.Repeat)]
    [InlineData("okay abbrechen", GlobalCommandIds.Cancel)]
    public void Interpret_WhenDigitsModeAndOkayAnchoredCommand_Executes(string transcript, string expectedCommandId)
    {
        var service = new FormVoiceCommandTranscriptInterpretationService();
        var contract = CreateMinimalContract();
        var context = CreateContext(contract);
        var field = CreateFieldSnapshot(inputMode: InputMode.Digits, codeStyle: false);

        var interpretation = service.Interpret(
            context,
            field,
            expectedInputMode: InputMode.Digits,
            transcript: transcript);

        Assert.True(interpretation.IsDigitsMode);
        Assert.True(interpretation.HasParsedCommand);
        Assert.Equal(expectedCommandId, interpretation.ParsedCommandId);
        Assert.True(interpretation.ShouldExecuteParsedCommandInDigitsMode);
    }

    [Fact]
    public void Interpret_WhenLiteralModeAndBareCommandWord_StaysContent()
    {
        var service = new FormVoiceCommandTranscriptInterpretationService();
        var contract = CreateMinimalContract();
        var context = CreateContext(contract);
        var field = CreateFieldSnapshot(inputMode: InputMode.Literal, codeStyle: false);

        var interpretation = service.Interpret(
            context,
            field,
            expectedInputMode: InputMode.Literal,
            transcript: "weiter");

        Assert.True(interpretation.IsLiteralMode);
        Assert.True(interpretation.HasParsedCommand);
        Assert.Equal(GlobalCommandIds.Next, interpretation.ParsedCommandId);
        Assert.False(interpretation.ShouldExecuteParsedCommand);
    }

    [Theory]
    [InlineData("okay weiter", GlobalCommandIds.Next)]
    [InlineData("okay abbrechen", GlobalCommandIds.Cancel)]
    public void Interpret_WhenLiteralModeAndOkayAnchoredCommand_Executes(string transcript, string expectedCommandId)
    {
        var service = new FormVoiceCommandTranscriptInterpretationService();
        var contract = CreateMinimalContract();
        var context = CreateContext(contract);
        var field = CreateFieldSnapshot(inputMode: InputMode.Literal, codeStyle: false);

        var interpretation = service.Interpret(
            context,
            field,
            expectedInputMode: InputMode.Literal,
            transcript: transcript);

        Assert.True(interpretation.IsLiteralMode);
        Assert.True(interpretation.HasParsedCommand);
        Assert.Equal(expectedCommandId, interpretation.ParsedCommandId);
        Assert.True(interpretation.ShouldExecuteParsedCommand);
    }

    [Theory]
    [InlineData("literal aus")]
    [InlineData("okay literal aus")]
    public void Interpret_WhenLiteralModeAndModeExit_ExecutesWithoutAnchor(string transcript)
    {
        var service = new FormVoiceCommandTranscriptInterpretationService();
        var contract = CreateMinimalContract();
        var context = CreateContext(contract);
        var field = CreateFieldSnapshot(inputMode: InputMode.Literal, codeStyle: false);

        var interpretation = service.Interpret(
            context,
            field,
            expectedInputMode: InputMode.Literal,
            transcript: transcript);

        // Der Befehl zum Beenden des wörtlichen Modus bleibt auch ohne Aktivierungsform ausführbar.
        Assert.True(interpretation.IsLiteralMode);
        Assert.True(interpretation.HasParsedCommand);
        Assert.Equal(GlobalCommandIds.InputModeLiteralOff, interpretation.ParsedCommandId);
        Assert.True(interpretation.ShouldExecuteParsedCommand);
    }

    [Fact]
    public void Interpret_WhenLiteralModeAndBareSpellingWord_StaysVerbatimContent()
    {
        var service = new FormVoiceCommandTranscriptInterpretationService();
        var contract = CreateMinimalContract();
        var context = CreateContext(contract);
        var field = CreateFieldSnapshot(inputMode: InputMode.Literal, codeStyle: false);

        var interpretation = service.Interpret(
            context,
            field,
            expectedInputMode: InputMode.Literal,
            transcript: "buchstabieren");

        // Im wörtlichen Modus wird „buchstabieren“ ohne Aktivierungsform nicht als Moduswechsel freigegeben.
        Assert.True(interpretation.IsLiteralMode);
        Assert.True(interpretation.HasParsedCommand);
        Assert.Equal(GlobalCommandIds.InputModeSpelling, interpretation.ParsedCommandId);
        Assert.False(interpretation.ShouldExecuteParsedCommand);
    }
}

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
        // Die beiden Befehlswörter bleiben im Ziffernmodus ohne Aktivierungsform für die weitere Eingabeinterpretation erhalten.
        var interpretation = InterpretDigitsCommand(transcript, expectedCommandId);

        Assert.False(interpretation.ShouldExecuteParsedCommandInDigitsMode);
    }

    [Theory]
    [InlineData("okay wiederholen", GlobalCommandIds.Repeat)]
    [InlineData("okay abbrechen", GlobalCommandIds.Cancel)]
    public void Interpret_WhenDigitsModeAndOkayAnchoredCommand_Executes(string transcript, string expectedCommandId)
    {
        var interpretation = InterpretDigitsCommand(transcript, expectedCommandId);

        Assert.True(interpretation.ShouldExecuteParsedCommandInDigitsMode);
    }

    [Fact]
    public void Interpret_WhenLiteralModeAndBareCommandWord_StaysContent()
    {
        var interpretation = InterpretTextField("weiter", InputMode.Literal);

        Assert.True(interpretation.IsLiteralMode);
        AssertParsedCommand(interpretation, GlobalCommandIds.Next);
        Assert.False(interpretation.ShouldExecuteParsedCommand);
    }

    [Theory]
    [InlineData("okay weiter", GlobalCommandIds.Next)]
    [InlineData("okay abbrechen", GlobalCommandIds.Cancel)]
    public void Interpret_WhenLiteralModeAndOkayAnchoredCommand_Executes(string transcript, string expectedCommandId)
    {
        var interpretation = InterpretTextField(transcript, InputMode.Literal);

        Assert.True(interpretation.IsLiteralMode);
        AssertParsedCommand(interpretation, expectedCommandId);
        Assert.True(interpretation.ShouldExecuteParsedCommand);
    }

    [Theory]
    [InlineData("literal aus")]
    [InlineData("okay literal aus")]
    public void Interpret_WhenLiteralModeAndModeExit_ExecutesWithoutAnchor(string transcript)
    {
        var interpretation = InterpretTextField(transcript, InputMode.Literal);

        // Der Befehl zum Beenden des wörtlichen Modus bleibt auch ohne Aktivierungsform ausführbar.
        Assert.True(interpretation.IsLiteralMode);
        AssertParsedCommand(interpretation, GlobalCommandIds.InputModeLiteralOff);
        Assert.True(interpretation.ShouldExecuteParsedCommand);
    }

    [Fact]
    public void Interpret_WhenLiteralModeAndBareSpellingWord_StaysVerbatimContent()
    {
        var interpretation = InterpretTextField("buchstabieren", InputMode.Literal);

        // Im wörtlichen Modus wird „buchstabieren“ ohne Aktivierungsform nicht als Moduswechsel freigegeben.
        Assert.True(interpretation.IsLiteralMode);
        AssertParsedCommand(interpretation, GlobalCommandIds.InputModeSpelling);
        Assert.False(interpretation.ShouldExecuteParsedCommand);
    }

    private static FormVoiceCommandTranscriptInterpretation InterpretDigitsCommand(
        string transcript,
        string expectedCommandId)
    {
        var interpretation = InterpretTextField(transcript, InputMode.Digits);

        Assert.True(interpretation.IsDigitsMode);
        AssertParsedCommand(interpretation, expectedCommandId);
        return interpretation;
    }
}

using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandTranscriptInterpretationTestScenario;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandTranscriptInterpretationServiceTests))]
public sealed class FormVoiceCommandTranscriptInterpretationModeSwitchCommandTests
{
    [Theory]
    [InlineData("buchstabieren", GlobalCommandIds.InputModeSpelling)]
    [InlineData("ziffernmodus", GlobalCommandIds.InputModeDigits)]
    [InlineData("spracheingabe", GlobalCommandIds.InputModeVoice)]
    [InlineData("tastatureingabe", GlobalCommandIds.InputModeKeyboard)]
    [InlineData("wörtlich", GlobalCommandIds.InputModeLiteral)]
    public void Interpret_WhenBareModeSwitchWordInValueField_EntersModeWithoutAnchor(
        string transcript,
        string expectedCommandId)
    {
        var (service, context, field) = CreateVoiceFieldScenario();

        var interpretation = service.Interpret(
            context,
            field,
            expectedInputMode: InputMode.Voice,
            transcript: transcript);

        // Alleinstehende Modusbefehle werden außerhalb des wörtlichen Modus auch ohne Aktivierungsform zur Ausführung freigegeben.
        Assert.True(interpretation.HasParsedCommand);
        Assert.Equal(expectedCommandId, interpretation.ParsedCommandId);
        Assert.True(interpretation.ShouldExecuteParsedCommand);
        Assert.Equal(CommandSignalClass.Clear, interpretation.CommandSignalClass);
    }

    [Fact]
    public void Interpret_WhenBareSpellingWordInChoiceField_EntersSpellingWithoutAnchor()
    {
        var service = new FormVoiceCommandTranscriptInterpretationService();
        var contract = CreateMinimalContract();
        var context = CreateContext(contract);
        var field = CreateCareChoiceFieldSnapshot();

        var interpretation = service.Interpret(
            context,
            field,
            expectedInputMode: InputMode.Voice,
            transcript: "buchstabieren");

        Assert.True(interpretation.HasParsedCommand);
        Assert.Equal(GlobalCommandIds.InputModeSpelling, interpretation.ParsedCommandId);
        Assert.True(interpretation.ShouldExecuteParsedCommand);
    }

    [Fact]
    public void Interpret_WhenAnchoredSpellingWordInValueField_StillEntersSpelling()
    {
        var (service, context, field) = CreateVoiceFieldScenario();

        var interpretation = service.Interpret(
            context,
            field,
            expectedInputMode: InputMode.Voice,
            transcript: "okay buchstabieren");

        Assert.True(interpretation.HasParsedCommand);
        Assert.Equal(GlobalCommandIds.InputModeSpelling, interpretation.ParsedCommandId);
        Assert.True(interpretation.ShouldExecuteParsedCommand);
    }

    [Fact]
    public void Interpret_WhenModeWordIsEmbeddedInFlowingValue_StaysContent()
    {
        var (service, context, field) = CreateVoiceFieldScenario();

        var interpretation = service.Interpret(
            context,
            field,
            expectedInputMode: InputMode.Voice,
            transcript: "ich moechte das jetzt buchstabieren bitte");

        Assert.False(interpretation.ShouldExecuteParsedCommand);
    }
}

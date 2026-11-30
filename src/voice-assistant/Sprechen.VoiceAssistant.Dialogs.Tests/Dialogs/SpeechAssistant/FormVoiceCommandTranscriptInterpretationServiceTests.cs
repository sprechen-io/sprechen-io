using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandTranscriptInterpretationTestScenario;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandTranscriptInterpretationServiceTests))]
public sealed class FormVoiceCommandTranscriptInterpretationServiceTests
{
    [Fact]
    public void Interpret_WhenCommandPrefixIsUsed_ParsesAndExecutesCommand()
    {
        var (service, context, field) = CreateVoiceFieldScenario();

        var interpretation = service.Interpret(
            context,
            field,
            expectedInputMode: InputMode.Voice,
            transcript: "kommando weiter");

        Assert.True(interpretation.HasExplicitCommandPrefix);
        Assert.True(interpretation.HasParsedCommand);
        Assert.Equal(GlobalCommandIds.Next, interpretation.ParsedCommandId);
        Assert.True(interpretation.ShouldExecuteParsedCommand);
        Assert.False(interpretation.ShouldExecuteParsedCommandInDigitsMode);
        Assert.Equal(CommandSignalClass.Clear, interpretation.CommandSignalClass);
    }

    [Fact]
    public void Interpret_WhenCommandWordEmbeddedInFlowingText_StaysContent()
    {
        var (service, context, field) = CreateVoiceFieldScenario();

        var interpretation = service.Interpret(
            context,
            field,
            expectedInputMode: InputMode.Voice,
            transcript: "ich gehe weiter nach hause");

        // Das eingebettete „weiter“ wird erkannt, aber ohne Aktivierungsform nicht zur Ausführung freigegeben.
        Assert.True(interpretation.HasParsedCommand);
        Assert.Equal(GlobalCommandIds.Next, interpretation.ParsedCommandId);
        Assert.False(interpretation.ShouldExecuteParsedCommand);
        Assert.Equal(CommandSignalClass.NoCommand, interpretation.CommandSignalClass);
    }

    [Theory]
    [InlineData("weiter", GlobalCommandIds.Next)]
    [InlineData("hilfe", GlobalCommandIds.Help)]
    [InlineData("abbrechen", GlobalCommandIds.Cancel)]
    [InlineData("wiederholen", GlobalCommandIds.Repeat)]
    public void Interpret_WhenIsolatedCommandWordWithoutAnchor_StaysContent(string transcript, string expectedCommandId)
    {
        var (service, context, field) = CreateVoiceFieldScenario();

        var interpretation = service.Interpret(
            context,
            field,
            expectedInputMode: InputMode.Voice,
            transcript: transcript);

        // Die vier gewöhnlichen Befehlswörter werden hier ohne Aktivierungsform nicht ausgeführt.
        Assert.True(interpretation.HasParsedCommand);
        Assert.Equal(expectedCommandId, interpretation.ParsedCommandId);
        Assert.False(interpretation.ShouldExecuteParsedCommand);
        Assert.Equal(CommandSignalClass.NoCommand, interpretation.CommandSignalClass);
    }

    [Theory]
    [InlineData("okay weiter", GlobalCommandIds.Next)]
    [InlineData("okay hilfe", GlobalCommandIds.Help)]
    [InlineData("okay abbrechen", GlobalCommandIds.Cancel)]
    [InlineData("okay wiederholen", GlobalCommandIds.Repeat)]
    public void Interpret_WhenCommandWordCarriesOkayAnchor_ExecutesCommand(string transcript, string expectedCommandId)
    {
        var (service, context, field) = CreateVoiceFieldScenario();

        var interpretation = service.Interpret(
            context,
            field,
            expectedInputMode: InputMode.Voice,
            transcript: transcript);

        // Die für diesen Test konfigurierte Aktivierungsform „okay“ erlaubt die Befehlsausführung.
        Assert.True(interpretation.HasParsedCommand);
        Assert.Equal(expectedCommandId, interpretation.ParsedCommandId);
        Assert.True(interpretation.ShouldExecuteParsedCommand);
        Assert.Equal(CommandSignalClass.Clear, interpretation.CommandSignalClass);
    }

    [Fact]
    public void Interpret_WhenTextContainsRepeatInsideFlowingText_DoesNotAutoExecute()
    {
        var (service, context, field) = CreateVoiceFieldScenario();

        var interpretation = service.Interpret(
            context,
            field,
            expectedInputMode: InputMode.Voice,
            transcript: "meine adresse ist wiederholen strasse 1");

        Assert.True(interpretation.HasParsedCommand);
        Assert.Equal(GlobalCommandIds.Repeat, interpretation.ParsedCommandId);
        Assert.False(interpretation.ShouldExecuteParsedCommand);
        Assert.Equal(CommandSignalClass.NoCommand, interpretation.CommandSignalClass);
    }

    [Fact]
    public void Interpret_WhenLeadingWakeWordCommandIsPresent_ExecutesCommandInTextField()
    {
        var service = new FormVoiceCommandTranscriptInterpretationService();
        var contract = CreateMinimalContract();
        var context = CreateContext(contract, ["Okay"]);
        var field = CreateFieldSnapshot(inputMode: InputMode.Voice, codeStyle: false);

        var interpretation = service.Interpret(
            context,
            field,
            expectedInputMode: InputMode.Voice,
            transcript: "Okay weiter");

        Assert.True(interpretation.HasExplicitCommandPrefix);
        Assert.True(interpretation.HasParsedCommand);
        Assert.Equal(GlobalCommandIds.Next, interpretation.ParsedCommandId);
        Assert.True(interpretation.ShouldExecuteParsedCommand);
        Assert.Equal(CommandSignalClass.Clear, interpretation.CommandSignalClass);
    }
}

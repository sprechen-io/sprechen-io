using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormTranscriptChoiceScenario;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandTranscriptInterpretationTestScenario;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandTranscriptInterpretationServiceTests))]
public sealed class FormVoiceCommandTranscriptInterpretationChoiceFieldTests
{
    [Fact]
    public void Interpret_WhenNonTextOptionLabelSpokenVerbatim_DoesNotExecuteCommand()
    {
        var interpretation = InterpretChoiceField("hilfe zur pflege", CreateCareChoiceFieldSnapshot());

        Assert.True(interpretation.HasParsedCommand);
        Assert.Equal(GlobalCommandIds.Help, interpretation.ParsedCommandId);
        Assert.False(interpretation.ShouldExecuteParsedCommand);
    }

    [Fact]
    public void Interpret_WhenNonTextOptionCodeSpokenVerbatim_DoesNotExecuteCommand()
    {
        var field = CreateSingleSelectFieldSnapshot(CreateOptions(
            ("weiter", "Etwas Anderes"),
            ("haushalt", "Hilfe im Haushalt")));

        var interpretation = InterpretChoiceField("weiter", field);

        Assert.True(interpretation.HasParsedCommand);
        Assert.Equal(GlobalCommandIds.Next, interpretation.ParsedCommandId);
        Assert.False(interpretation.ShouldExecuteParsedCommand);
    }

    [Fact]
    public void Interpret_WhenNonTextIsolatedCommandWord_StaysContent()
    {
        var interpretation = InterpretChoiceField("hilfe", CreateCareChoiceFieldSnapshot());

        // Im Auswahlfeld bleibt „hilfe“ ohne Aktivierungsform Eingabe; eine Optionsauswahl wird hier noch nicht durchgeführt.
        Assert.True(interpretation.HasParsedCommand);
        Assert.Equal(GlobalCommandIds.Help, interpretation.ParsedCommandId);
        Assert.False(interpretation.ShouldExecuteParsedCommand);
    }

    [Fact]
    public void Interpret_WhenNonTextOkayAnchoredCommandWord_ExecutesCommand()
    {
        var interpretation = InterpretChoiceField("okay hilfe", CreateCareChoiceFieldSnapshot());

        Assert.True(interpretation.HasParsedCommand);
        Assert.Equal(GlobalCommandIds.Help, interpretation.ParsedCommandId);
        Assert.True(interpretation.ShouldExecuteParsedCommand);
    }

    [Fact]
    public void Interpret_WhenNonTextExplicitCommandPrefixCollidesWithOption_ExecutesCommand()
    {
        var interpretation = InterpretChoiceField("befehl hilfe", CreateCareChoiceFieldSnapshot());

        Assert.True(interpretation.HasExplicitCommandPrefix);
        Assert.True(interpretation.HasParsedCommand);
        Assert.Equal(GlobalCommandIds.Help, interpretation.ParsedCommandId);
        Assert.True(interpretation.ShouldExecuteParsedCommand);
    }

    [Fact]
    public void Interpret_WhenNonTextSafetyCommandWordCollidesWithOptionLabel_StaysContentSelection()
    {
        var field = CreateSingleSelectFieldSnapshot(CreateOptions(
            ("abbrechen", "Abbrechen"),
            ("weiter", "Weiter")));

        var interpretation = InterpretChoiceField("abbrechen", field);

        // Die Option „Abbrechen“ darf ohne Aktivierungsform keinen Abbruchbefehl auslösen.
        Assert.True(interpretation.HasParsedCommand);
        Assert.Equal(GlobalCommandIds.Cancel, interpretation.ParsedCommandId);
        Assert.False(interpretation.ShouldExecuteParsedCommand);
    }
}

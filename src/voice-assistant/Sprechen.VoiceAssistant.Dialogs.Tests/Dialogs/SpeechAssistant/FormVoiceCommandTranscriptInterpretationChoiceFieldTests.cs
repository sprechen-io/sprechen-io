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

        AssertParsedCommand(interpretation, GlobalCommandIds.Help);
        Assert.False(interpretation.ShouldExecuteParsedCommand);
    }

    [Fact]
    public void Interpret_WhenNonTextOptionCodeSpokenVerbatim_DoesNotExecuteCommand()
    {
        var field = CreateSingleSelectFieldSnapshot(CreateOptions(
            ("weiter", "Etwas Anderes"),
            ("haushalt", "Hilfe im Haushalt")));

        var interpretation = InterpretChoiceField("weiter", field);

        AssertParsedCommand(interpretation, GlobalCommandIds.Next);
        Assert.False(interpretation.ShouldExecuteParsedCommand);
    }

    [Fact]
    public void Interpret_WhenNonTextIsolatedCommandWord_StaysContent()
    {
        var interpretation = InterpretChoiceField("hilfe", CreateCareChoiceFieldSnapshot());

        // Im Auswahlfeld bleibt „hilfe“ ohne Aktivierungsform Eingabe; eine Optionsauswahl wird hier noch nicht durchgeführt.
        AssertParsedCommand(interpretation, GlobalCommandIds.Help);
        Assert.False(interpretation.ShouldExecuteParsedCommand);
    }

    [Fact]
    public void Interpret_WhenNonTextOkayAnchoredCommandWord_ExecutesCommand()
    {
        var interpretation = InterpretChoiceField("okay hilfe", CreateCareChoiceFieldSnapshot());

        AssertParsedCommand(interpretation, GlobalCommandIds.Help);
        Assert.True(interpretation.ShouldExecuteParsedCommand);
    }

    [Fact]
    public void Interpret_WhenNonTextExplicitCommandPrefixCollidesWithOption_ExecutesCommand()
    {
        var interpretation = InterpretChoiceField("befehl hilfe", CreateCareChoiceFieldSnapshot());

        Assert.True(interpretation.HasExplicitCommandPrefix);
        AssertParsedCommand(interpretation, GlobalCommandIds.Help);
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
        AssertParsedCommand(interpretation, GlobalCommandIds.Cancel);
        Assert.False(interpretation.ShouldExecuteParsedCommand);
    }
}

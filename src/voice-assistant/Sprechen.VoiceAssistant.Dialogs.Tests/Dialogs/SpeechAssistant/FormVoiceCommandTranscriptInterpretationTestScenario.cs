using System.Collections.Immutable;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandTranscriptInterpretationTestScenario
{
    internal static FormVoiceCommandTranscriptInterpretation InterpretTextField(
        string transcript,
        InputMode inputMode = InputMode.Voice,
        ImmutableArray<string> wakeWordSuffixes = default)
        => Interpret(transcript, CreateTextFieldSnapshot(inputMode), inputMode, wakeWordSuffixes);

    internal static FormVoiceCommandTranscriptInterpretation InterpretChoiceField(
        string transcript,
        FormFieldSnapshot field)
        => Interpret(transcript, field, InputMode.Voice, wakeWordSuffixes: default);

    private static FormVoiceCommandTranscriptInterpretation Interpret(
        string transcript,
        FormFieldSnapshot field,
        InputMode expectedInputMode,
        ImmutableArray<string> wakeWordSuffixes)
    {
        var service = new FormVoiceCommandTranscriptInterpretationService();
        var contract = NameFieldFormTestFixture.CreateMinimalContract();
        var context = CreateContext(contract, wakeWordSuffixes);
        return service.Interpret(context, field, expectedInputMode, transcript);
    }

    internal static void AssertParsedCommand(
        FormVoiceCommandTranscriptInterpretation interpretation,
        string expectedCommandId)
    {
        Assert.True(interpretation.HasParsedCommand);
        Assert.Equal(expectedCommandId, interpretation.ParsedCommandId);
    }

    internal static void AssertClearExecutableCommand(
        FormVoiceCommandTranscriptInterpretation interpretation,
        string expectedCommandId)
    {
        AssertParsedCommand(interpretation, expectedCommandId);
        Assert.True(interpretation.ShouldExecuteParsedCommand);
        Assert.Equal(CommandSignalClass.Clear, interpretation.CommandSignalClass);
    }

    internal static FormFieldSnapshot CreateCareChoiceFieldSnapshot()
    {
        return CreateSingleSelectFieldSnapshot(
        [
            new FormChoiceOption("pflege", "Hilfe zur Pflege"),
            new FormChoiceOption("haushalt", "Hilfe im Haushalt")
        ]);
    }

    internal static FormFieldSnapshot CreateSingleSelectFieldSnapshot(ImmutableArray<FormChoiceOption> options)
        => FormVoiceCommandFieldSnapshotTestFixture.CreateEditableField(
            new FormFieldIdentitySnapshot(FieldId: "choice", VariableId: "choice", FieldGroupId: "main"),
            fieldGroupTitle: "Main",
            label: "Auswahl",
            inputMode: InputMode.Voice,
            valueTypeKind: ValueTypeKinds.Enum,
            options: options);

    private static FormFieldSnapshot CreateTextFieldSnapshot(InputMode inputMode)
        => FormVoiceCommandFieldSnapshotTestFixture.CreateEditableField(
            new FormFieldIdentitySnapshot(FieldId: "name", VariableId: "name", FieldGroupId: "main"),
            fieldGroupTitle: "Main",
            label: "Name",
            inputMode: inputMode,
            valueTypeKind: ValueTypeKinds.String,
            options: []);

    private static FormVoiceCommandContext CreateContext(FormContract contract, ImmutableArray<string> wakeWordSuffixes)
    {
        // Diese Tests verwenden standardmäßig „okay“ als akzeptierte Aktivierungsform im Sitzungskontext.
        if (wakeWordSuffixes.IsDefaultOrEmpty)
        {
            wakeWordSuffixes = ["okay"];
        }

        var form = FormVoiceCommandContextFixture.CreateGermanForm("current", "Teil 1");
        var application = FormVoiceCommandContextFixture.CreateGermanApplication("app", "App", form);

        return FormVoiceCommandContextFixture.CreateEmptyContext(
            new FormVoiceCommandSessionIdentity("de", "app", "current", wakeWordSuffixes),
            new VoiceDialogSettings(),
            application,
            form,
            contract);
    }
}
